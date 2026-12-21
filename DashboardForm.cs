using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class DashboardForm : Form
{
    private readonly Label _salesValue = KpiValue();
    private readonly Label _salesDelta = DeltaLabel();
    private readonly Label _transactionsValue = KpiValue();
    private readonly Label _transactionsDelta = DeltaLabel();
    private readonly Label _cashValue = KpiValue();
    private readonly Label _cashDelta = DeltaLabel();
    private readonly Label _mpesaValue = KpiValue();
    private readonly Label _mpesaDelta = DeltaLabel();
    private readonly Label _outValue = KpiValue();
    private readonly Label _outDelta = DeltaLabel();
    private readonly WeeklyChart _chart = new WeeklyChart();
    private readonly ListView _recent = Theme.CreateListView();
    private readonly TextBox _recentSearch = new TextBox
    {
        Font = Theme.SmallFont,
        Dock = DockStyle.Top,
        Height = 28,
        Margin = new Padding(0, 0, 0, 8),
        PlaceholderText = LocaleService.T("dashboard.search_placeholder", "Search invoice, customer or payment...")
    };
    private DataTable _recentData = new DataTable();
    private ListViewItem _hoveredRecentItem;

    public DashboardForm()
    {
        Text = LocaleService.T("dashboard.title", "Dashboard");
        BackColor = Theme.Background;
        Font = Theme.BodyFont;
        BuildInterface();
        VisibleChanged += (s, e) => { if (Visible && IsHandleCreated) LoadData(); };
        LoadData();
    }

    private static Label KpiValue()
    {
        return new Label
        {
            Text = "0",
            Font = Theme.NumberFont,
            ForeColor = Theme.Ink,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
    }

    private static Label DeltaLabel()
    {
        return new Label
        {
            Text = string.Empty,
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 136));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        TableLayoutPanel kpis = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        for (int i = 0; i < 5; i++)
            kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

        kpis.Controls.Add(KpiCard(LocaleService.T("dashboard.kpi.sales_today", "Sales Today"), LocaleService.T("dashboard.kpi.vs_yesterday", "vs yesterday"), _salesValue, _salesDelta, Theme.Maroon, () => OpenKpiTarget("sales_today")), 0, 0);
        kpis.Controls.Add(KpiCard(LocaleService.T("dashboard.kpi.transactions", "Transactions"), LocaleService.T("dashboard.kpi.completed_today", "completed today"), _transactionsValue, _transactionsDelta, Theme.Primary, () => OpenKpiTarget("transactions")), 1, 0);
        kpis.Controls.Add(KpiCard(LocaleService.T("dashboard.kpi.cash_today", "Cash Today"), LocaleService.T("dashboard.kpi.cash_sales", "cash sales"), _cashValue, _cashDelta, Theme.Success, () => OpenKpiTarget("cash_today")), 2, 0);
        kpis.Controls.Add(KpiCard(LocaleService.T("dashboard.kpi.mpesa_today", "M-Pesa Today"), LocaleService.T("dashboard.kpi.mobile_payments", "mobile payments"), _mpesaValue, _mpesaDelta, Theme.Warning, () => OpenKpiTarget("mpesa_today")), 3, 0);
        kpis.Controls.Add(KpiCard(LocaleService.T("dashboard.kpi.out_of_stock", "Out of Stock"), LocaleService.T("dashboard.kpi.needs_restock", "needs restock"), _outValue, _outDelta, Theme.Danger, () => OpenKpiTarget("out_of_stock")), 4, 0);
        root.Controls.Add(kpis, 0, 0);

        root.Controls.Add(BuildQuickActions(), 0, 1);

        TableLayoutPanel body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = new Padding(0, 12, 0, 0)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        body.Controls.Add(BuildChartCard(), 0, 0);
        body.Controls.Add(BuildRecentCard(), 1, 0);
        root.Controls.Add(body, 0, 2);

        Controls.Add(root);
    }

    private static Panel KpiCard(string title, string hint, Label value, Label delta, Color accent, Action onClick)
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 8, 0);
        card.Padding = new Padding(14, 14, 14, 14);
        card.Cursor = Cursors.Hand;

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label titleLabel = new Label
        {
            Text = title.ToUpperInvariant(),
            Font = Theme.SectionFont,
            ForeColor = accent,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        Label hintLabel = new Label
        {
            Text = hint,
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        Label actionLabel = new Label
        {
            Text = "->",
            Font = Theme.SmallFont,
            ForeColor = accent,
            AutoSize = false,
            Size = new Size(28, 22),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            TextAlign = ContentAlignment.MiddleCenter
        };
        if (accent == Theme.Danger)
            value.ForeColor = Theme.Danger;

        layout.Controls.Add(titleLabel, 0, 0);
        layout.Controls.Add(hintLabel, 0, 1);
        layout.Controls.Add(value, 0, 2);
        layout.Controls.Add(delta, 0, 3);
        card.Controls.Add(layout);
        card.Controls.Add(actionLabel);

        void Hover(bool active)
        {
            card.BackColor = active ? Theme.PrimarySoft : Theme.Paper;
            layout.BackColor = card.BackColor;
        }
        card.MouseEnter += (s, e) => Hover(true);
        card.MouseLeave += (s, e) => Hover(false);
        foreach (Control child in card.Controls)
        {
            child.MouseEnter += (s, e) => Hover(true);
            child.MouseLeave += (s, e) => Hover(false);
            child.Click += (s, e) => onClick();
        }
        card.Click += (s, e) => onClick();
        return card;
    }

    private static void OpenKpiTarget(string key)
    {
        if (MainForm.Current == null) return;
        switch (key)
        {
            case "sales_today":
            case "cash_today":
            case "mpesa_today":
                ((ReportsForm)MainForm.Current.OpenChild<ReportsForm>()).SelectDefaultReport();
                break;
            case "transactions":
                ((TransactionsForm)MainForm.Current.OpenChild<TransactionsForm>()).ApplyFilter();
                break;
            case "out_of_stock":
                MainForm.Current.OpenChild<RestockForm>();
                break;
        }
    }

    private Panel BuildQuickActions()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(10, 8, 10, 8);

        FlowLayoutPanel actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        actions.Controls.Add(QuickAction(LocaleService.T("dashboard.action.new_sale", "New Sale"), "sale", (s, e) => MainForm.Current?.OpenChild<POSForm>()));
        actions.Controls.Add(QuickAction(LocaleService.T("dashboard.action.receive_stock", "Receive Stock"), "restock", (s, e) => MainForm.Current?.OpenChild<RestockForm>()));
        actions.Controls.Add(QuickAction(LocaleService.T("dashboard.action.add_product", "Add Product"), "add", (s, e) =>
        {
            using ProductEditForm form = new ProductEditForm();
            if (form.ShowDialog(this) == DialogResult.OK) LoadData();
        }));
        actions.Controls.Add(QuickAction(LocaleService.T("dashboard.action.close_shift", "Close Shift"), "clock", (s, e) =>
            MessageBox.Show(LocaleService.T("dashboard.close_shift.message", "Shift close is handled by the counter terminal."), LocaleService.T("dashboard.action.close_shift", "Close Shift"),
                MessageBoxButtons.OK, MessageBoxIcon.Information)));

        card.Controls.Add(actions);
        return card;
    }

    private static Button QuickAction(string text, string iconKey, EventHandler handler)
    {
        Button button = Theme.ActionButton(text, iconKey);
        button.AutoSize = false;
        button.Size = new Size(190, 40);
        button.Margin = new Padding(0, 1, 10, 0);
        button.Click += handler;
        return button;
    }

    private Panel BuildChartCard()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 10, 0);
        card.Padding = new Padding(14, 10, 14, 10);

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

        Label heading = Theme.Heading(LocaleService.T("dashboard.chart.heading", "Last seven days"));
        heading.Font = Theme.HeadingFont;
        heading.Dock = DockStyle.Fill;
        heading.Margin = Padding.Empty;

        TableLayoutPanel legend = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        legend.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        legend.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        legend.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        legend.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        legend.Controls.Add(LegendKey(Theme.GreyBar, LocaleService.T("dashboard.chart.past_days", "Past days")), 0, 0);
        legend.Controls.Add(LegendKey(Theme.Maroon, LocaleService.T("dashboard.chart.today", "Today")), 1, 0);
        legend.Controls.Add(new Label
        {
            Text = LocaleService.T("dashboard.chart.hover_hint", "Hover a bar for value"),
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Margin = new Padding(14, 3, 0, 0)
        }, 2, 0);

        _chart.Dock = DockStyle.Fill;
        _chart.Margin = new Padding(0, 4, 0, 0);

        layout.Controls.Add(Theme.SectionLabel(LocaleService.T("dashboard.chart.section", "Sales rhythm")), 0, 0);
        layout.Controls.Add(heading, 0, 1);
        layout.Controls.Add(legend, 0, 2);
        Label partialNote = new Label
        {
            Text = LocaleService.T("dashboard.chart.partial_note", "Today is partial"),
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 0, 0, 0)
        };
        layout.Controls.Add(_chart, 0, 3);
        layout.Controls.Add(partialNote, 0, 4);
        card.Controls.Add(layout);
        return card;
    }

    private static Control LegendKey(Color colour, string text)
    {
        FlowLayoutPanel panel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        panel.Controls.Add(new Label
        {
            BackColor = colour,
            Size = new Size(11, 11),
            Margin = new Padding(0, 4, 6, 0)
        });
        panel.Controls.Add(new Label
        {
            Text = text,
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Margin = new Padding(0, 3, 0, 0)
        });
        return panel;
    }

    private Panel BuildRecentCard()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(14, 10, 14, 10);

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label heading = Theme.Heading(LocaleService.T("dashboard.recent.heading", "Latest transactions"));
        heading.Font = Theme.HeadingFont;
        heading.Dock = DockStyle.Fill;
        heading.Margin = Padding.Empty;

        _recent.Dock = DockStyle.Fill;
        _recent.Margin = Padding.Empty;
        _recent.MultiSelect = false;
        _recent.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _recent.Font = Theme.SmallFont;
        _recent.OwnerDraw = true;
        _recent.Columns.Add(LocaleService.T("dashboard.col.invoice", "Invoice"), 112);
        _recent.Columns.Add(LocaleService.T("dashboard.col.customer", "Customer"), 140);
        _recent.Columns.Add(LocaleService.T("dashboard.col.payment", "Payment"), 82);
        _recent.Columns.Add(LocaleService.T("dashboard.col.total", "Total"), 112, HorizontalAlignment.Right);
        _recent.Columns.Add(LocaleService.T("dashboard.col.time", "Time"), 54);
        _recent.Columns.Add(LocaleService.T("dashboard.col.status", "Status"), 70);
        _recent.Columns.Add(LocaleService.T("dashboard.col.action", "Action"), 56);
        _recent.DrawItem += RecentDrawItem;
        _recent.DrawSubItem += RecentDrawSubItem;
        _recent.Resize += (s, e) => ResizeRecentColumns();
        _recent.MouseMove += RecentMouseMove;
        _recent.MouseLeave += (s, e) => SetHoveredRecentItem(null);
        _recent.MouseClick += RecentMouseClick;

        _recentSearch.TextChanged += (s, e) => FillRecent();

        layout.Controls.Add(Theme.SectionLabel(LocaleService.T("dashboard.recent.section", "Recent activity")), 0, 0);
        layout.Controls.Add(heading, 0, 1);
        layout.Controls.Add(_recentSearch, 0, 2);
        layout.Controls.Add(_recent, 0, 3);
        card.Controls.Add(layout);
        return card;
    }

    private void RecentMouseClick(object sender, MouseEventArgs e)
    {
        ListViewItem item = _recent.GetItemAt(e.X, e.Y);
        if (item != null) OpenReceipt(item);
    }

    private void RecentMouseMove(object sender, MouseEventArgs e)
    {
        SetHoveredRecentItem(_recent.GetItemAt(e.X, e.Y));
    }

    private void SetHoveredRecentItem(ListViewItem item)
    {
        if (ReferenceEquals(item, _hoveredRecentItem)) return;
        if (_hoveredRecentItem != null) _recent.Invalidate(_hoveredRecentItem.Bounds);
        _hoveredRecentItem = item;
        if (_hoveredRecentItem != null) _recent.Invalidate(_hoveredRecentItem.Bounds);
        _recent.Cursor = item == null ? Cursors.Default : Cursors.Hand;
    }

    private void RecentDrawItem(object sender, DrawListViewItemEventArgs e)
    {
        e.DrawDefault = false;
        Color background = ReferenceEquals(e.Item, _hoveredRecentItem) ? Theme.MaroonSoft : Theme.Paper;
        using SolidBrush brush = new SolidBrush(background);
        e.Graphics.FillRectangle(brush, e.Bounds);
    }

    private void RecentDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
    {
        e.DrawDefault = false;
        Rectangle bounds = e.Bounds;
        bool hovered = ReferenceEquals(e.Item, _hoveredRecentItem);
        Color background = hovered ? Theme.MaroonSoft : Theme.Paper;
        using SolidBrush brush = new SolidBrush(background);
        e.Graphics.FillRectangle(brush, bounds);

        TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        if (e.ColumnIndex == 0)
        {
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.SmallFont,
                new Rectangle(bounds.X + 6, bounds.Y, bounds.Width - 10, bounds.Height),
                hovered ? Theme.Maroon : Theme.Ink, flags);
            return;
        }

        if (e.ColumnIndex == 2)
        {
            DrawPaymentCell(e.Graphics, bounds, e.SubItem.Text);
            return;
        }

        if (e.ColumnIndex == 3)
        {
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.SectionFont,
                new Rectangle(bounds.X + 4, bounds.Y, bounds.Width - 10, bounds.Height), Theme.Ink,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        if (e.ColumnIndex == 4)
        {
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.TinyFont,
                new Rectangle(bounds.X + 6, bounds.Y, bounds.Width - 10, bounds.Height), Theme.Muted, flags);
            return;
        }

        if (e.ColumnIndex == 5)
        {
            DrawPill(e.Graphics, bounds, LocaleService.T("dashboard.status.paid", "Paid"));
            return;
        }

        if (e.ColumnIndex == 6)
        {
            TextRenderer.DrawText(e.Graphics, "→", Theme.SmallFont, bounds,
                hovered ? Theme.Maroon : Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.SmallFont,
            new Rectangle(bounds.X + 6, bounds.Y, bounds.Width - 10, bounds.Height), Theme.Ink, flags);
    }

    private static void DrawPaymentCell(Graphics graphics, Rectangle bounds, string text)
    {
        string value = (text ?? string.Empty).ToLowerInvariant();
        Color back = Color.FromArgb(0xEC, 0xFD, 0xF5);
        Color fore = Color.FromArgb(0x16, 0x7A, 0x54);
        if (value.Contains("pesa"))
        {
            back = Color.FromArgb(0xFF, 0xF7, 0xED);
            fore = Color.FromArgb(0x9A, 0x34, 0x10);
        }
        else if (value.Contains("card"))
        {
            back = Color.FromArgb(0xEE, 0xF2, 0xFF);
            fore = Color.FromArgb(0x1D, 0x4E, 0xD8);
        }
        using SolidBrush pill = new SolidBrush(back);
        graphics.FillRectangle(pill, new Rectangle(bounds.X + 6, bounds.Y + 7, bounds.Width - 12, 18));
        TextRenderer.DrawText(graphics, text, Theme.TinyFont,
            new Rectangle(bounds.X + 6, bounds.Y + 7, bounds.Width - 12, 18), fore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static void DrawPill(Graphics graphics, Rectangle bounds, string text)
    {
        Rectangle pill = new Rectangle(bounds.X + 8, bounds.Y + 8, bounds.Width - 16, 18);
        using SolidBrush brush = new SolidBrush(Theme.Success);
        graphics.FillRectangle(brush, pill);
        TextRenderer.DrawText(graphics, text, Theme.TinyFont, pill, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void OpenReceipt(ListViewItem item)
    {
        string invoice = item.Tag as string;
        if (string.IsNullOrWhiteSpace(invoice)) return;
        new ReceiptForm(invoice).ShowDialog(this);
    }

    private void ResizeRecentColumns()
    {
        if (_recent.Columns.Count < 7 || _recent.ClientSize.Width <= 0) return;
        int width = _recent.ClientSize.Width - 4;
        int invoice = 112;
        int payment = 82;
        int total = 112;
        int time = 54;
        int status = 70;
        int action = 56;
        _recent.Columns[0].Width = invoice;
        _recent.Columns[2].Width = payment;
        _recent.Columns[3].Width = total;
        _recent.Columns[4].Width = time;
        _recent.Columns[5].Width = status;
        _recent.Columns[6].Width = action;
        _recent.Columns[1].Width = Math.Max(90, width - invoice - payment - total - time - status - action);
    }

    private void LoadData()
    {
        decimal today = Convert.ToDecimal(Database.Scalar(
            "SELECT IFNULL(SUM(Total), 0) FROM Sales WHERE date(SaleDate) = date('now', 'localtime')"));
        decimal yesterday = Convert.ToDecimal(Database.Scalar(
            "SELECT IFNULL(SUM(Total), 0) FROM Sales WHERE date(SaleDate) = date('now', 'localtime', '-1 day')"));
        long transactions = Convert.ToInt64(Database.Scalar(
            "SELECT COUNT(*) FROM Sales WHERE date(SaleDate) = date('now', 'localtime')"));
        long transactionsYesterday = Convert.ToInt64(Database.Scalar(
            "SELECT COUNT(*) FROM Sales WHERE date(SaleDate) = date('now', 'localtime', '-1 day')"));
        decimal cash = Convert.ToDecimal(Database.Scalar(
            "SELECT IFNULL(SUM(Amount), 0) FROM vSalePayments WHERE date(SaleDate) = date('now', 'localtime') AND upper(Method) = 'CASH'"));
        decimal mpesa = Convert.ToDecimal(Database.Scalar(
            "SELECT IFNULL(SUM(Amount), 0) FROM vSalePayments WHERE date(SaleDate) = date('now', 'localtime') AND upper(Method) LIKE '%MPESA%'"));
        long outOfStock = Convert.ToInt64(Database.Scalar("SELECT COUNT(*) FROM Products WHERE StockLevel <= 0"));

        _salesValue.Text = Theme.Money(today);
        decimal salesDelta = today - yesterday;
        decimal salesPercent = yesterday == 0 ? 0 : Math.Abs(salesDelta) / yesterday * 100m;
        string salesArrow = salesDelta >= 0 ? "↑" : "↓";
        _salesDelta.Text = salesPercent == 0
            ? LocaleService.T("dashboard.delta.no_change_yesterday", "No change vs yesterday")
            : salesArrow + " " + salesPercent.ToString("0") + LocaleService.T("dashboard.delta.percent_vs_yesterday", "% vs yesterday (") + Theme.Money0(yesterday) + ")";
        _salesDelta.ForeColor = salesDelta >= 0 ? Theme.Success : Theme.Danger;

        _transactionsValue.Text = transactions.ToString();
        long transactionDelta = transactions - transactionsYesterday;
        _transactionsDelta.Text = transactionDelta == 0
            ? string.Empty
            : (transactionDelta > 0 ? "↑ +" + transactionDelta : "↓ " + transactionDelta) + LocaleService.T("dashboard.delta.vs_yesterday", " vs yesterday");
        _transactionsDelta.ForeColor = transactionDelta >= 0 ? Theme.Success : Theme.Danger;

        _cashValue.Text = Theme.Money(cash);
        _cashDelta.Text = transactions < 5
            ? string.Empty
            : today == 0 ? LocaleService.T("dashboard.delta.zero_percent_today", "0% of today") : (cash / today * 100).ToString("0") + LocaleService.T("dashboard.delta.percent_of_today", "% of today");
        _cashDelta.ForeColor = Theme.Muted;

        _mpesaValue.Text = Theme.Money(mpesa);
        _mpesaDelta.Text = transactions < 5
            ? string.Empty
            : today == 0 ? LocaleService.T("dashboard.delta.zero_percent_today", "0% of today") : (mpesa / today * 100).ToString("0") + LocaleService.T("dashboard.delta.percent_of_today", "% of today");
        _mpesaDelta.ForeColor = Theme.Muted;

        _outValue.Text = outOfStock.ToString();
        _outDelta.Text = outOfStock == 0 ? LocaleService.T("dashboard.delta.all_lines_stocked", "All lines stocked") : LocaleService.T("dashboard.delta.needs_restock_now", "needs restock now");
        _outDelta.ForeColor = outOfStock == 0 ? Theme.Success : Theme.Danger;

        DataTable data = Database.Query(@"SELECT date(SaleDate) AS Day, SUM(Total) AS Total
                                          FROM Sales WHERE SaleDate >= @from
                                          GROUP BY date(SaleDate) ORDER BY Day",
            command => command.Parameters.AddWithValue("@from", DateTime.Today.AddDays(-6).ToString("yyyy-MM-dd")));

        Dictionary<string, decimal> totals = new Dictionary<string, decimal>();
        foreach (DataRow row in data.Rows)
            totals[Convert.ToString(row["Day"])] = Convert.ToDecimal(row["Total"]);
        _chart.SetData(totals);

        _recentData = Database.Query(@"SELECT s.InvoiceNo, c.Name AS Customer, s.Total, s.SaleDate, s.PaymentMethod
                                       FROM Sales s JOIN Customers c ON c.Id = s.CustomerId
                                       ORDER BY s.SaleDate DESC LIMIT 12");
        FillRecent();
    }

    private void FillRecent()
    {
        _recent.Items.Clear();
        string term = _recentSearch.Text.Trim();
        foreach (DataRow row in _recentData.Rows)
        {
            string invoice = row["InvoiceNo"].ToString();
            string customer = row["Customer"].ToString();
            string payment = row["PaymentMethod"].ToString();
            if (term.Length > 0 &&
                !invoice.Contains(term, StringComparison.OrdinalIgnoreCase) &&
                !customer.Contains(term, StringComparison.OrdinalIgnoreCase) &&
                !payment.Contains(term, StringComparison.OrdinalIgnoreCase))
                continue;

            ListViewItem item = new ListViewItem(InvoiceLastFour(invoice)) { Tag = invoice };
            item.SubItems.Add(customer);
            item.SubItems.Add(PaymentBadge(payment));
            item.SubItems.Add(Theme.Money(Convert.ToDecimal(row["Total"])));
            item.SubItems.Add(Convert.ToDateTime(row["SaleDate"]).ToString("HH:mm"));
            item.SubItems.Add(LocaleService.T("dashboard.status.paid", "Paid"));
            item.SubItems.Add(string.Empty);
            item.ToolTipText = invoice + LocaleService.T("dashboard.recent.click_receipt_suffix", "  |  Click to view receipt");
            _recent.Items.Add(item);
        }
    }

    private static string InvoiceLastFour(string invoice)
    {
        string digits = new string((invoice ?? string.Empty).Where(char.IsDigit).ToArray());
        string tail = digits.Length >= 4 ? digits.Substring(digits.Length - 4) : digits;
        return "INV-" + tail;
    }

    private static string PaymentBadge(string payment)
    {
        string value = (payment ?? "Sale").Trim().ToUpperInvariant();
        return value.Length > 12 ? value.Substring(0, 12) : value;
    }

    private static void ApplyPaymentColours(ListViewItem.ListViewSubItem cell, string payment)
    {
        string value = (payment ?? string.Empty).ToLowerInvariant();
        if (value.Contains("pesa"))
        {
            cell.BackColor = Color.FromArgb(0xFF, 0xF7, 0xED);
            cell.ForeColor = Color.FromArgb(0x9A, 0x34, 0x10);
        }
        else if (value.Contains("card"))
        {
            cell.BackColor = Color.FromArgb(0xEE, 0xF2, 0xFF);
            cell.ForeColor = Color.FromArgb(0x1D, 0x4E, 0xD8);
        }
        else
        {
            cell.BackColor = Color.FromArgb(0xEC, 0xFD, 0xF5);
            cell.ForeColor = Color.FromArgb(0x16, 0x7A, 0x54);
        }
    }

    private sealed class WeeklyChart : Control
    {
        private readonly List<RectangleF> _bars = new List<RectangleF>();
        private readonly List<string> _labels = new List<string>();
        private readonly List<decimal> _values = new List<decimal>();
        private readonly ToolTip _tooltip = new ToolTip();
        private Dictionary<string, decimal> _totals = new Dictionary<string, decimal>();
        private int _hoverIndex = -1;

        public WeeklyChart()
        {
            DoubleBuffered = true;
            BackColor = Theme.Paper;
            Margin = Padding.Empty;
            MouseMove += ChartMouseMove;
            MouseLeave += (s, e) =>
            {
                _hoverIndex = -1;
                _tooltip.Hide(this);
                Invalidate();
            };
        }

        public void SetData(Dictionary<string, decimal> totals)
        {
            _totals = totals ?? new Dictionary<string, decimal>();
            _tooltip.Hide(this);
            Invalidate();
        }

        private void ChartMouseMove(object sender, MouseEventArgs e)
        {
            int found = -1;
            for (int i = 0; i < _bars.Count; i++)
            {
                if (_bars[i].Contains(e.Location))
                {
                    found = i;
                    break;
                }
            }
            if (found == _hoverIndex) return;
            _hoverIndex = found;
            if (found >= 0)
                _tooltip.Show(_labels[found] + "\n" + Theme.Money(_values[found]), this, e.X + 14, e.Y + 14);
            else
                _tooltip.Hide(this);
            Invalidate();
        }

        private static decimal NiceStep(decimal raw)
        {
            if (raw <= 0) return 100m;
            double magnitude = Math.Pow(10, Math.Floor(Math.Log10((double)raw)));
            double normalized = (double)raw / magnitude;
            double nice = normalized <= 1 ? 1
                : normalized <= 2 ? 2
                : normalized <= 2.5 ? 2.5
                : normalized <= 5 ? 5
                : 10;
            return (decimal)(nice * magnitude);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            _bars.Clear();
            _labels.Clear();
            _values.Clear();
            if (Width < 120 || Height < 100) return;

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int left = 52;
            int right = Width - 8;
            int top = 12;
            int bottom = Height - 30;
            if (bottom <= top) return;

            decimal dataMaximum = Math.Max(1, _totals.Values.DefaultIfEmpty(0).Max());
            decimal step = NiceStep(dataMaximum / 4m);
            decimal maximum = step * 4m;
            using Font small = Theme.Sans(8F);
            using Pen grid = new Pen(Theme.Border) { DashStyle = DashStyle.Dot };
            using SolidBrush muted = new SolidBrush(Theme.Muted);
            using SolidBrush ink = new SolidBrush(Theme.Ink);
            StringFormat centre = new StringFormat { Alignment = StringAlignment.Center };
            StringFormat rightFormat = new StringFormat { Alignment = StringAlignment.Far };

            for (int i = 0; i <= 4; i++)
            {
                int y = top + (bottom - top) * i / 4;
                graphics.DrawLine(grid, left, y, right, y);
                decimal tick = maximum - step * i;
                string label = tick >= 1000 ? (tick / 1000m).ToString("0.#") + "k" : tick.ToString("0");
                graphics.DrawString(label, small, muted, new RectangleF(0, y - 7, left - 10, 16), rightFormat);
            }

            double slot = (right - left) / 7.0;
            double barWidth = Math.Max(20, slot * 0.68);
            for (int i = 0; i < 7; i++)
            {
                DateTime day = DateTime.Today.AddDays(-6 + i);
                decimal value = _totals.TryGetValue(day.ToString("yyyy-MM-dd"), out decimal found) ? found : 0;
                double barHeight = (bottom - top) * (double)(value / maximum);
                float x = (float)(left + i * slot + (slot - barWidth) / 2);
                float y = (float)(bottom - Math.Max(barHeight, 2));
                RectangleF bar = new RectangleF(x, y, (float)barWidth, (float)Math.Max(barHeight, 2));

                _bars.Add(bar);
                _labels.Add(day.ToString("ddd dd"));
                _values.Add(value);

                bool today = day.Date == DateTime.Today;
                Color fill = today ? Theme.Maroon : Color.FromArgb(0xCB, 0xD5, 0xE1);
                if (i == _hoverIndex)
                    fill = today ? Theme.MaroonDark : Color.FromArgb(0x94, 0xA3, 0xB8);
                using SolidBrush barBrush = new SolidBrush(fill);
                graphics.FillRectangle(barBrush, bar);

                graphics.DrawString(value.ToString("N0"), small, ink,
                    new RectangleF((float)(left + i * slot - 6), Math.Max(top, y - 16), (float)slot + 12, 14), centre);
                graphics.DrawString(day.ToString("ddd dd"), small, muted,
                    new RectangleF((float)(left + i * slot), bottom + 8, (float)slot, 16), centre);
            }
        }
    }
}
