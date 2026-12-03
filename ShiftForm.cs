using System;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class ShiftForm : Form
{
    private readonly Label _status = new Label { Font = Theme.Sans(11F, FontStyle.Bold), AutoSize = true, ForeColor = Theme.Ink };
    private readonly Label _report = new Label { Font = Theme.MonoFont, AutoSize = true, ForeColor = Theme.Ink, MaximumSize = new Size(900, 0) };
    private readonly NumericUpDown _amount = new NumericUpDown { DecimalPlaces = 2, Maximum = 1000000, Width = 140, Font = Theme.UiFont };
    private readonly TextBox _reason = new TextBox { Width = 240, Font = Theme.UiFont, PlaceholderText = LocaleService.T("shift.reason_placeholder", "Reason / note") };

    public ShiftForm()
    {
        Text = LocaleService.T("shift.title", "Shifts & Cash Drawer");
        BackColor = Theme.Background;
        Dock = DockStyle.Fill;

        Panel card = new Panel { Dock = DockStyle.Top, Height = 360, BackColor = Color.White, Padding = new Padding(20) };
        Label title = new Label { Text = LocaleService.T("shift.control", "Shift Control"), Font = Theme.Sans(16F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
        _status.Location = new Point(20, 56);
        Button open = Action(LocaleService.T("shift.open", "Open Shift"), 20, 96, (s, e) => OpenShift());
        Button paidIn = Action(LocaleService.T("shift.paid_in", "Paid In"), 160, 96, (s, e) => Drawer("PaidIn"));
        Button paidOut = Action(LocaleService.T("shift.paid_out", "Paid Out"), 300, 96, (s, e) => Drawer("PaidOut"));
        Button drop = Action(LocaleService.T("shift.safe_drop", "Safe Drop"), 440, 96, (s, e) => Drawer("Drop"));
        Button close = Action(LocaleService.T("shift.close_z", "Close Shift (Z)"), 580, 96, (s, e) => CloseShift());
        _amount.Location = new Point(20, 146);
        _reason.Location = new Point(170, 146);
        Label hint = new Label { Text = LocaleService.T("shift.amount_hint", "Amount + reason used for open float, paid in/out, drop, or closing cash count."), AutoSize = true, ForeColor = Theme.Muted, Location = new Point(20, 180) };
        card.Controls.AddRange(new Control[] { title, _status, open, paidIn, paidOut, drop, close, _amount, _reason, hint });
        Controls.Add(card);

        Panel reportCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20), AutoScroll = true };
        Label rptTitle = new Label { Text = LocaleService.T("shift.report_title", "X / Z Report"), Font = Theme.Sans(14F, FontStyle.Bold), AutoSize = true, Dock = DockStyle.Top };
        _report.Location = new Point(20, 50);
        reportCard.Controls.Add(_report);
        reportCard.Controls.Add(rptTitle);
        Controls.Add(reportCard);
        reportCard.BringToFront();

        Load += (s, e) => RefreshStatus();
    }

    private Button Action(string text, int x, int y, EventHandler click)
    {
        Button b = Theme.ActionButton(text, "report");
        b.Location = new Point(x, y);
        b.Size = new Size(130, 38);
        b.Click += click;
        return b;
    }

    private void RefreshStatus()
    {
        Shift shift = ShiftService.GetOpenShift(1);
        if (shift == null)
        {
            _status.Text = LocaleService.T("shift.status.none", "No open shift. Enter opening float and click Open Shift.");
            _report.Text = "";
            return;
        }
        _status.Text = $"{LocaleService.T("shift.status.open", "Open shift")} #{shift.Id} | {LocaleService.T("shift.status.cashier", "Cashier")}: {shift.Cashier} | {LocaleService.T("shift.status.opened", "Opened")}: {shift.OpenedAt:g} | {LocaleService.T("shift.status.float", "Float")}: {Theme.Money(shift.OpeningFloat)}";
        ShowReport(shift.Id);
    }

    private void ShowReport(int shiftId)
    {
        ShiftReport r = ShiftService.BuildReport(shiftId);
        string closed = r.ClosedAt.HasValue ? r.ClosedAt.Value.ToString("g") : LocaleService.T("shift.report.open", "OPEN");
        _report.Text =
            $"{LocaleService.T("shift.report.shift", "Shift")}: {r.ShiftId}\n{LocaleService.T("shift.report.cashier", "Cashier")}: {r.Cashier}\n{LocaleService.T("shift.report.opened", "Opened")}: {r.OpenedAt:g}\n{LocaleService.T("shift.report.closed", "Closed")}: {closed}\n\n" +
            $"{LocaleService.T("shift.report.opening_float", "Opening float:  ")}{Theme.Money(r.OpeningFloat)}\n{LocaleService.T("shift.report.cash_sales", "Cash sales:     ")}{Theme.Money(r.CashSales)}\n{LocaleService.T("shift.report.paid_in", "Paid in:        ")}{Theme.Money(r.PaidIn)}\n{LocaleService.T("shift.report.paid_out", "Paid out:       ")}{Theme.Money(r.PaidOut)}\n{LocaleService.T("shift.report.safe_drops", "Safe drops:     ")}{Theme.Money(r.Drops)}\n{LocaleService.T("shift.report.refunds", "Refunds:        ")}{Theme.Money(r.Refunds)}\n\n" +
            $"{LocaleService.T("shift.report.expected_cash", "Expected cash:  ")}{Theme.Money(r.ExpectedCash)}\n{LocaleService.T("shift.report.closing_cash", "Closing cash:   ")}{Theme.Money(r.ClosingCash)}\n{LocaleService.T("shift.report.over_short", "Over/Short:     ")}{Theme.Money(r.OverShort)}";
    }

    private void OpenShift()
    {
        try
        {
            ShiftService.OpenShift(AppSession.CashierName, _amount.Value, 1);
            RefreshStatus();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, LocaleService.T("shift.msgbox.title", "Shift"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void Drawer(string type)
    {
        try
        {
            Shift shift = ShiftService.GetOpenShift(1);
            if (shift == null) { MessageBox.Show(LocaleService.T("shift.msg.open_first", "Open a shift first."), LocaleService.T("shift.msgbox.title", "Shift"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrWhiteSpace(_reason.Text) && type != "Drop") { MessageBox.Show(LocaleService.T("shift.msg.reason_required", "Reason is required."), LocaleService.T("shift.msgbox.title", "Shift"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            ShiftService.AddDrawerEvent(shift.Id, type, _amount.Value, _reason.Text, AppSession.CashierName);
            _reason.Clear(); _amount.Value = 0; RefreshStatus();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, LocaleService.T("shift.msgbox.title", "Shift"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void CloseShift()
    {
        try
        {
            Shift shift = ShiftService.GetOpenShift(1);
            if (shift == null) { MessageBox.Show(LocaleService.T("shift.msg.none_open", "No open shift."), LocaleService.T("shift.msgbox.title", "Shift"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            ShiftReport report = ShiftService.CloseShift(shift.Id, _amount.Value, AppSession.CashierName);
            ShowReport(report.ShiftId);
            _status.Text = LocaleService.T("shift.status.closed", "Shift closed. Z report generated.");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, LocaleService.T("shift.msgbox.title", "Shift"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}