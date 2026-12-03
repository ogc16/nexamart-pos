using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

/// <summary>
/// Touch-first checkout dialog. Supports any number of payment lines, for
/// example part cash and part mobile money, and shows the change due in a
/// deliberately large typeface.
/// </summary>
public sealed class PaymentForm : Form
{
    private readonly decimal _total;
    private readonly string _cashier;
    private readonly bool _stockOverride;
    private readonly List<PaymentLine> _payments = new List<PaymentLine>();
    private readonly List<Button> _methodButtons = new List<Button>();

    private readonly TextBox _amount = new TextBox
    {
        Font = Theme.Sans(20F, FontStyle.Bold),
        TextAlign = HorizontalAlignment.Right,
        BorderStyle = BorderStyle.FixedSingle,
        Dock = DockStyle.Fill
    };
    private readonly TextBox _reference = new TextBox
    {
        Font = Theme.Sans(10F),
        BorderStyle = BorderStyle.FixedSingle,
        Dock = DockStyle.Fill,
        PlaceholderText = LocaleService.T("payment.reference_optional", "Reference (optional)")
    };
    private readonly DataGridView _grid = new DataGridView();
    private readonly Label _totalValue = new Label();
    private readonly Label _paidValue = new Label();
    private readonly Label _remainingValue = new Label();
    private readonly Label _changeValue = new Label();
    private readonly Label _status = new Label();
    private readonly Button _complete = new Button();
    private string _method = "Cash";

    public PaymentForm(decimal total, string cashier, bool stockOverride = false, string preselectMethod = null, bool exactAmount = false)
    {
        _total = Math.Round(total, 2);
        _cashier = string.IsNullOrWhiteSpace(cashier) ? AppSession.CashierName : cashier;
        _stockOverride = stockOverride;

        Text = LocaleService.T("payment.take_payment", "Take Payment") + " - " + LocaleService.ShopName;
        ClientSize = new Size(940, 620);
        MinimumSize = new Size(860, 580);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        MaximizeBox = true;
        ShowInTaskbar = false;
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        KeyPreview = true;
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
        };

        BuildInterface();
        string initial = !string.IsNullOrWhiteSpace(preselectMethod) ? preselectMethod : (LocaleService.PaymentMethods.Count > 0 ? LocaleService.PaymentMethods[0] : "Cash");
        SelectMethod(initial);
        if (exactAmount)
        {
            _amount.Text = _total.ToString("0.00", CultureInfo.InvariantCulture);
            _amount.SelectionStart = _amount.TextLength;
        }
        UpdateSummary();
        ActiveControl = _amount;
        Shown += (s, e) => _amount.Focus();
    }

    public IReadOnlyList<PaymentLine> Payments => _payments;

    public decimal ChangeDue => _payments.Sum(payment => payment.Change);

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16),
            BackColor = Theme.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        Controls.Add(root);

        root.Controls.Add(BuildPaymentList(), 0, 0);
        root.Controls.Add(BuildKeypad(), 1, 0);
    }

    private Control BuildPaymentList()
    {
        TableLayoutPanel left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Background,
            Margin = new Padding(0, 0, 12, 0)
        };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 148));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));

        Panel totalCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.SuccessSoft,
            Padding = new Padding(18, 10, 18, 8),
            Margin = new Padding(0, 0, 0, 10)
        };
        Label totalCaption = new Label
        {
            Text = LocaleService.T("payment.total_due", "TOTAL DUE"),
            Font = Theme.SectionFont,
            ForeColor = Theme.Success,
            AutoSize = true,
            Location = new Point(18, 10)
        };
        _totalValue.Text = LocaleService.Money(_total);
        _totalValue.Font = Theme.Sans(30F, FontStyle.Bold);
        _totalValue.ForeColor = Theme.Success;
        _totalValue.AutoSize = true;
        _totalValue.Location = new Point(16, 30);
        Label cashier = new Label
        {
            Text = LocaleService.T("payment.cashier", "Cashier") + ": " + _cashier,
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        totalCard.Controls.AddRange(new Control[] { totalCaption, _totalValue, cashier });
        totalCard.Resize += (s, e) => cashier.Location = new Point(
            Math.Max(18, totalCard.Width - cashier.Width - 18), 14);
        if (_stockOverride)
        {
            Label overrideLabel = new Label
            {
                Text = LocaleService.T("payment.admin_stock_override", "ADMIN STOCK OVERRIDE"),
                Font = Theme.Sans(8F, FontStyle.Bold),
                ForeColor = Theme.Danger,
                AutoSize = true,
                BackColor = Color.White,
                Padding = new Padding(6, 3, 6, 3)
            };
            overrideLabel.Location = new Point(18, 68);
            totalCard.Controls.Add(overrideLabel);
        }
        left.Controls.Add(totalCard, 0, 0);

        _grid.Dock = DockStyle.Fill;
        Theme.StyleGrid(_grid);
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowTemplate.Height = 38;
        _grid.ColumnHeadersHeight = 34;
        _grid.MultiSelect = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("payment.method", "Method"), FillWeight = 38 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = LocaleService.T("payment.applied", "Applied"),
            Width = 88,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = LocaleService.T("payment.tendered", "Tendered"),
            Width = 88,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = LocaleService.T("payment.change", "Change"),
            Width = 82,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("payment.reference", "Reference"), FillWeight = 32 });
        _grid.Columns.Add(new DataGridViewButtonColumn
        {
            HeaderText = "",
            Text = LocaleService.T("payment.remove", "Remove"),
            UseColumnTextForButtonValue = true,
            Width = 74,
            FlatStyle = FlatStyle.Flat
        });
        _grid.CellContentClick += (s, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= _payments.Count) return;
            if (e.ColumnIndex != 5) return;
            _payments.RemoveAt(e.RowIndex);
            UpdateSummary();
            SetStatus(LocaleService.T("payment.payment_removed", "Payment removed."), Theme.Muted);
        };
        left.Controls.Add(_grid, 0, 1);

        Panel summary = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Margin = new Padding(0, 10, 0, 10),
            Padding = new Padding(16, 10, 16, 8)
        };
        _paidValue.Text = LocaleService.Money(0m);
        _paidValue.Font = Theme.Sans(11F, FontStyle.Bold);
        _paidValue.ForeColor = Theme.Ink;
        _paidValue.AutoSize = true;
        _paidValue.Location = new Point(16, 12);
        Label paidCaption = new Label
        {
            Text = LocaleService.T("payment.paid_so_far", "Paid so far"),
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(150, 14)
        };
        _remainingValue.Text = LocaleService.Money(_total);
        _remainingValue.Font = Theme.Sans(11F, FontStyle.Bold);
        _remainingValue.ForeColor = Theme.Danger;
        _remainingValue.AutoSize = true;
        _remainingValue.Location = new Point(16, 40);
        Label remainingCaption = new Label
        {
            Text = LocaleService.T("payment.balance", "Balance"),
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(150, 42)
        };
        Label changeCaption = new Label
        {
            Text = LocaleService.T("payment.change_due", "CHANGE DUE"),
            Font = Theme.SectionFont,
            ForeColor = Theme.Success,
            AutoSize = true,
            Location = new Point(16, 76)
        };
        _changeValue.Text = LocaleService.Money(0m);
        _changeValue.Font = Theme.Sans(30F, FontStyle.Bold);
        _changeValue.ForeColor = Theme.Muted;
        _changeValue.AutoSize = true;
        _changeValue.Location = new Point(120, 70);
        summary.Controls.AddRange(new Control[]
        {
            _paidValue, paidCaption, _remainingValue, remainingCaption, changeCaption, _changeValue
        });
        left.Controls.Add(summary, 0, 2);

        _complete.Text = LocaleService.T("payment.complete_sale", "COMPLETE SALE");
        _complete.Font = Theme.Sans(14F, FontStyle.Bold);
        _complete.BackColor = Theme.Success;
        _complete.ForeColor = Color.White;
        _complete.FlatStyle = FlatStyle.Flat;
        _complete.FlatAppearance.BorderSize = 0;
        _complete.Dock = DockStyle.Fill;
        _complete.Cursor = Cursors.Hand;
        _complete.Enabled = false;
        _complete.Click += CompleteClicked;
        left.Controls.Add(_complete, 0, 3);

        return left;
    }

    private Control BuildKeypad()
    {
        TableLayoutPanel right = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            BackColor = Theme.Background,
            Margin = new Padding(0)
        };
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        Label methodHeader = new Label
        {
            Text = LocaleService.T("payment.payment_method", "PAYMENT METHOD"),
            Font = Theme.SectionFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        right.Controls.Add(methodHeader, 0, 0);

        TableLayoutPanel methods = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Theme.Background,
            Margin = new Padding(0, 0, 0, 8)
        };
        methods.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        methods.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        methods.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
        methods.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
        methods.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34F));

        IReadOnlyList<string> available = LocaleService.PaymentMethods;
        for (int i = 0; i < 6; i++)
        {
            string label = i < available.Count ? available[i] : string.Empty;
            Button button = new Button
            {
                Text = label,
                Dock = DockStyle.Fill,
                Font = Theme.Sans(9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Theme.Ink,
                Cursor = Cursors.Hand,
                Margin = new Padding(3)
            };
            button.FlatAppearance.BorderColor = Theme.Border;
            button.FlatAppearance.BorderSize = 1;
            button.Visible = label.Length > 0;
            button.Tag = label;
            button.Click += (s, e) => SelectMethod((string)((Button)s).Tag);
            _methodButtons.Add(button);
            methods.Controls.Add(button, i % 2, i / 2);
        }
        right.Controls.Add(methods, 0, 1);

        Panel amountPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        Label amountCaption = new Label
        {
            Text = LocaleService.T("payment.amount", "AMOUNT"),
            Font = Theme.SectionFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(0, 0)
        };
        _amount.Location = new Point(0, 22);
        _amount.Height = 42;
        _amount.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _amount.Width = amountPanel.Width;
        _amount.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                AddPaymentClicked(s, e);
            }
        };
        amountPanel.Controls.AddRange(new Control[] { amountCaption, _amount });
        amountPanel.Resize += (s, e) => _amount.Width = Math.Max(120, amountPanel.Width);
        right.Controls.Add(amountPanel, 0, 2);

        Panel referencePanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        _reference.Location = new Point(0, 6);
        _reference.Height = 30;
        _reference.Width = referencePanel.Width;
        _reference.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        referencePanel.Controls.Add(_reference);
        referencePanel.Resize += (s, e) => _reference.Width = Math.Max(120, referencePanel.Width);
        right.Controls.Add(referencePanel, 0, 3);

        right.Controls.Add(BuildNumericPad(), 0, 4);

        TableLayoutPanel actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background,
            Margin = new Padding(0, 6, 0, 4)
        };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
        Button add = new Button
        {
            Text = LocaleService.T("payment.add_payment", "ADD PAYMENT"),
            Dock = DockStyle.Fill,
            Font = Theme.Sans(11F, FontStyle.Bold),
            BackColor = Theme.Primary,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 4, 0)
        };
        add.FlatAppearance.BorderSize = 0;
        add.Click += AddPaymentClicked;
        Button cancel = new Button
        {
            Text = LocaleService.T("payment.cancel", "Cancel"),
            Dock = DockStyle.Fill,
            Font = Theme.Sans(10F, FontStyle.Bold),
            BackColor = Color.White,
            ForeColor = Theme.Ink,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Margin = new Padding(4, 0, 0, 0)
        };
        cancel.FlatAppearance.BorderColor = Theme.Border;
        cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        actions.Controls.Add(add, 0, 0);
        actions.Controls.Add(cancel, 1, 0);
        right.Controls.Add(actions, 0, 5);

        _status.Text = LocaleService.T("payment.enter_amount_prompt", "Enter an amount and tap Add Payment.");
        _status.Font = Theme.SmallFont;
        _status.ForeColor = Theme.Muted;
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        right.Controls.Add(_status, 0, 6);

        return right;
    }

    private Control BuildNumericPad()
    {
        TableLayoutPanel pad = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 5,
            BackColor = Theme.Background,
            Margin = new Padding(0, 0, 0, 2)
        };
        for (int column = 0; column < 3; column++)
            pad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        for (int row = 0; row < 5; row++)
            pad.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));

        string[,] keys =
        {
            { "7", "8", "9" },
            { "4", "5", "6" },
            { "1", "2", "3" },
            { "0", ".", "Ã¢â€ Â" },
            { "C", "00", "Exact" }
        };

        for (int row = 0; row < 5; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                string key = keys[row, column];
                string display = key == "Exact" ? LocaleService.T("payment.exact", "Exact") : key;
                Button button = new Button
                {
                    Text = display,
                    Dock = DockStyle.Fill,
                    Font = Theme.Sans(key == "Exact" ? 8.5F : 14F, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.White,
                    ForeColor = Theme.Ink,
                    Margin = new Padding(3),
                    Cursor = Cursors.Hand
                };
                button.FlatAppearance.BorderColor = Theme.Border;
                button.FlatAppearance.MouseOverBackColor = Theme.PrimarySoft;
                button.Click += (s, e) => PressKey(key);
                pad.Controls.Add(button, column, row);
            }
        }

        return pad;
    }

    private void PressKey(string key)
    {
        if (key == "C") { _amount.Clear(); return; }
        if (key == "Ã¢â€ Â")
        {
            if (_amount.TextLength > 0)
                _amount.Text = _amount.Text.Substring(0, _amount.TextLength - 1);
            return;
        }
        if (key == "Exact")
        {
            decimal remaining = Math.Max(0m, _total - _payments.Sum(payment => payment.Amount));
            _amount.Text = remaining.ToString("0.00", CultureInfo.InvariantCulture);
            _amount.SelectionStart = _amount.TextLength;
            return;
        }

        string current = _amount.Text;
        string next = current + key;
        if (key == "." && current.Contains(".")) return;
        int dot = next.IndexOf('.');
        if (dot >= 0 && next.Length - dot - 1 > 2) return;
        if (current == "0" && key != ".") current = string.Empty;
        _amount.Text = current + key;
        _amount.SelectionStart = _amount.TextLength;
    }

    private void SelectMethod(string method)
    {
        if (string.IsNullOrWhiteSpace(method)) return;
        _method = method;
        foreach (Button button in _methodButtons)
        {
            bool selected = string.Equals(Convert.ToString(button.Tag), method, StringComparison.OrdinalIgnoreCase);
            button.BackColor = selected ? Theme.Primary : Color.White;
            button.ForeColor = selected ? Color.White : Theme.Ink;
            button.FlatAppearance.BorderColor = selected ? Theme.PrimaryDark : Theme.Border;
        }
        _reference.PlaceholderText = PosSaleService.IsCash(_method)
            ? LocaleService.T("payment.cash_received_change_calculated", "Cash received (change is calculated)")
            : string.Equals(_method, "Store Credit", StringComparison.OrdinalIgnoreCase)
                ? LocaleService.T("payment.store_credit_code_required", "Store credit code (required)")
                : LocaleService.T("payment.reference_optional", "Reference (optional)");
    }

    private void AddPaymentClicked(object sender, EventArgs e)
    {
        decimal paid = _payments.Sum(payment => payment.Amount);
        decimal remaining = Math.Max(0m, _total - paid);
        if (remaining <= 0.009m)
        {
            SetStatus(LocaleService.T("payment.already_fully_paid", "This sale is already fully paid."), Theme.Warning);
            return;
        }

        if (!TryParseAmount(_amount.Text, out decimal entered) || entered <= 0m)
        {
            SetStatus(LocaleService.T("payment.enter_amount_greater_than_zero", "Enter an amount greater than zero."), Theme.Danger);
            return;
        }

        try
        {
            if (string.Equals(_method, "Store Credit", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(_reference.Text))
            {
                SetStatus(LocaleService.T("payment.enter_store_credit_code", "Enter store credit code in Reference."), Theme.Danger);
                return;
            }
            if (string.Equals(_method, "Store Credit", StringComparison.OrdinalIgnoreCase))
            {
                var sc = StoreCreditService.FindActiveByCode(_reference.Text.Trim());
                if (sc == null || sc.Balance <= 0.009m) { SetStatus(LocaleService.T("payment.store_credit_not_found_or_empty", "Store credit not found or empty."), Theme.Danger); return; }
                entered = Math.Min(entered, sc.Balance);
                _amount.Text = entered.ToString("0.00", CultureInfo.InvariantCulture);
            }
            PaymentLine line = PosSaleService.AllocatePayment(_method, entered, remaining);
            line.Reference = _reference.Text.Trim();
            _payments.Add(line);
            _amount.Clear();
            _reference.Clear();
            UpdateSummary();

            if (line.Change > 0m)
                SetStatus(LocaleService.T("payment.change_due_status", "Change due: ") + LocaleService.Money(line.Change), Theme.Success);
            else if (line.Amount < Math.Round(entered, 2))
                SetStatus(LocaleService.T("payment.added_prefix", "Added ") + LocaleService.Money(line.Amount) + LocaleService.T("payment.capped_at_amount_due_suffix", " (capped at amount due)."), Theme.Muted);
            else
                SetStatus(line.Method + LocaleService.T("payment.payment_added_suffix", " payment added."), Theme.Success);
        }
        catch (Exception exception)
        {
            SetStatus(exception.Message, Theme.Danger);
        }
    }

    private void CompleteClicked(object sender, EventArgs e)
    {
        decimal paid = _payments.Sum(payment => payment.Amount);
        if (_total > 0.009m && paid < _total - 0.009m)
        {
            SetStatus(LocaleService.T("payment.balance_still_due", "Balance still due: ") + LocaleService.Money(_total - paid), Theme.Danger);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    private void UpdateSummary()
    {
        decimal paid = _payments.Sum(payment => payment.Amount);
        decimal remaining = Math.Max(0m, _total - paid);
        decimal change = _payments.Sum(payment => payment.Change);

        _grid.Rows.Clear();
        foreach (PaymentLine payment in _payments)
        {
            int index = _grid.Rows.Add(
                payment.Method,
                LocaleService.Money(payment.Amount),
                LocaleService.Money(payment.Tendered),
                payment.Change > 0m ? LocaleService.Money(payment.Change) : "-",
                payment.Reference);
            _grid.Rows[index].Tag = payment;
        }

        _totalValue.Text = LocaleService.Money(_total);
        _paidValue.Text = LocaleService.Money(paid);
        _remainingValue.Text = remaining <= 0.009m ? LocaleService.T("payment.paid_in_full", "PAID IN FULL") : LocaleService.Money(remaining);
        _remainingValue.ForeColor = remaining <= 0.009m ? Theme.Success : Theme.Danger;
        _changeValue.Text = LocaleService.Money(change);
        _changeValue.ForeColor = change > 0m ? Theme.Success : Theme.Muted;
        _complete.Enabled = _total <= 0.009m || paid >= _total - 0.009m;
    }

    private void SetStatus(string message, Color colour)
    {
        _status.Text = message;
        _status.ForeColor = colour;
    }

    private static bool TryParseAmount(string text, out decimal value)
    {
        string raw = (text ?? string.Empty).Trim();
        if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.CurrentCulture, out value)) return true;
        if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out value)) return true;
        return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.GetCultureInfo("en-KE"), out value);
    }

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
