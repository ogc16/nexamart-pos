using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class TransactionsForm : Form
{
    private readonly DateTimePicker _from = new DateTimePicker { Font = Theme.UiFont, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Width = 130 };
    private readonly DateTimePicker _to = new DateTimePicker { Font = Theme.UiFont, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Width = 130 };
    private readonly TextBox _search = Theme.SearchBox(LocaleService.T("transactions.searchPlaceholder", "Search invoice, customer, amount..."));
    private readonly DataGridView _grid = new DataGridView();
    private readonly DataGridView _items = new DataGridView();
    private readonly Label _detailHeader = new Label { Text = LocaleService.T("transactions.selectTransaction", "Select a transaction"), Font = Theme.Sans(14F, FontStyle.Bold), ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 30 };
    private readonly Label _detailMeta = new Label { Text = LocaleService.T("transactions.saleDetailsHere", "Sale details appear here"), Font = Theme.SmallFont, ForeColor = Theme.Muted, Dock = DockStyle.Top, Height = 22 };
    private readonly Label _detailTotals = new Label { Text = "", Font = Theme.SmallFont, ForeColor = Theme.Ink, Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(0, 8, 0, 0) };
    private readonly Label _count = new Label { Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _salesLbl = Stat("0", LocaleService.T("transactions.statTransactions", "Transactions"));
    private readonly Label _totalLbl = Stat(Theme.Money(0), LocaleService.T("transactions.statTotalSales", "Total Sales"));
    private readonly Label _refundLbl = Stat(Theme.Money(0), LocaleService.T("transactions.statRefunded", "Refunded"));
    private SplitContainer _split;
    private int _pendingSplit = 360;
    private long _selectedSaleId;
    private string _selectedInvoice = string.Empty;
    private bool _loading;

    public TransactionsForm()
    {
        Text = LocaleService.T("transactions.title", "Sales History");
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        DateTime today = DateTime.Today;
        _from.Value = new DateTime(today.Year, today.Month, 1);
        _to.Value = today;
        VisibleChanged += (s, e) => { if (Visible && IsHandleCreated && !_loading) ApplyFilter(); };
        ApplyFilter();
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Theme.Background, Margin = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.Controls.Add(BuildStats(), 0, 0);
        root.Controls.Add(BuildToolbar(), 0, 1);
        root.Controls.Add(BuildBody(), 0, 2);
        root.Controls.Add(BuildFooter(), 0, 3);
        Controls.Add(root);
    }

    private static Label Stat(string value, string caption) => new Label { Text = value, Tag = caption, Font = Theme.Sans(16F, FontStyle.Bold), ForeColor = Theme.Ink, AutoSize = true };
    private static Panel StatCard(Label value, Color accent)
    {
        Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12, 8, 12, 8) };
        Panel bar = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent };
        Label cap = new Label { Text = value.Tag?.ToString() ?? "", Dock = DockStyle.Bottom, Height = 18, Font = Theme.SmallFont, ForeColor = Theme.Muted };
        value.Dock = DockStyle.Fill; value.AutoSize = false; value.TextAlign = ContentAlignment.MiddleLeft;
        card.Controls.Add(value); card.Controls.Add(cap); card.Controls.Add(bar);
        return card;
    }

    private Control BuildStats()
    {
        TableLayoutPanel panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(16, 12, 16, 0), Margin = Padding.Empty };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        panel.Controls.Add(StatCard(_salesLbl, Theme.Primary), 0, 0);
        panel.Controls.Add(StatCard(_totalLbl, Theme.Success), 1, 0);
        panel.Controls.Add(StatCard(_refundLbl, Theme.Danger), 2, 0);
        return panel;
    }

    private Control BuildToolbar()
    {
        Panel bar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 10, 16, 10), Margin = new Padding(16, 0, 16, 12) };
        TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 9, RowCount = 1, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));

        Label fromL = Cap(LocaleService.T("transactions.from", "From")); Label toL = Cap(LocaleService.T("transactions.to", "To")); toL.TextAlign = ContentAlignment.MiddleCenter;
        _from.Dock = DockStyle.Fill; _from.Margin = new Padding(0, 4, 8, 4);
        _to.Dock = DockStyle.Fill; _to.Margin = new Padding(0, 4, 8, 4);
        _search.Dock = DockStyle.Fill; _search.Margin = new Padding(0, 2, 8, 2);
        _search.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; ApplyFilter(); } };

        Button filter = MkBtn(LocaleService.T("transactions.filter", "Filter"), false); filter.Click += (s, e) => ApplyFilter();
        Button view = MkBtn(LocaleService.T("transactions.view", "View"), false); view.Click += (s, e) => LoadSelected();
        Button receipt = MkBtn(LocaleService.T("transactions.receipt", "Receipt"), false); receipt.Click += (s, e) => ReprintSelected();
        Button refund = MkBtn(LocaleService.T("transactions.refund", "Refund"), true); refund.Click += (s, e) => RefundSelected();

        layout.Controls.Add(fromL, 0, 0); layout.Controls.Add(_from, 1, 0); layout.Controls.Add(toL, 2, 0); layout.Controls.Add(_to, 3, 0);
        layout.Controls.Add(filter, 4, 0); layout.Controls.Add(_search, 5, 0); layout.Controls.Add(view, 6, 0); layout.Controls.Add(receipt, 7, 0); layout.Controls.Add(refund, 8, 0);
        bar.Controls.Add(layout);
        return bar;
    }

    private static Label Cap(string t) => new Label { Text = t, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Muted, Font = Theme.SmallFont, Margin = Padding.Empty };
    private static Button MkBtn(string text, bool primary) { Button b = Theme.ActionButton(text, primary ? "delete" : "product", primary); b.Image = null; b.Padding = new Padding(4); b.TextAlign = ContentAlignment.MiddleCenter; b.Dock = DockStyle.Fill; b.AutoSize = false; b.MinimumSize = Size.Empty; b.Margin = new Padding(0, 2, 6, 2); return b; }

    private Control BuildBody()
    {
        _split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 16, BackColor = Theme.Background, Margin = new Padding(16, 0, 16, 0) };
        _split.Panel1MinSize = 0; _split.Panel2MinSize = 0;
        _split.Panel1.BackColor = Color.White; _split.Panel1.Padding = new Padding(12);
        _split.Panel2.BackColor = Color.White; _split.Panel2.Padding = new Padding(14);

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill; _grid.ReadOnly = true; _grid.AutoGenerateColumns = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; _grid.MultiSelect = false;
        _grid.RowTemplate.Height = 34; _grid.ColumnHeadersHeight = 36;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", DataPropertyName = "Id", Visible = false });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "InvoiceNo", HeaderText = LocaleService.T("transactions.colInvoice", "Invoice"), DataPropertyName = "InvoiceNo", Width = 150 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "SaleDate", HeaderText = LocaleService.T("transactions.colDate", "Date"), DataPropertyName = "SaleDate", Width = 140 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "CustomerName", HeaderText = LocaleService.T("transactions.colCustomer", "Customer"), DataPropertyName = "CustomerName", Width = 160 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Cashier", HeaderText = LocaleService.T("transactions.colCashier", "Cashier"), DataPropertyName = "Cashier", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ItemCount", HeaderText = LocaleService.T("transactions.colItems", "Items"), DataPropertyName = "ItemCount", Width = 60, DefaultCellStyle = RightAlign() });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Total", HeaderText = LocaleService.T("transactions.colTotal", "Total"), DataPropertyName = "Total", Width = 110, DefaultCellStyle = MoneyCell() });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "PaymentMethod", HeaderText = LocaleService.T("transactions.colPayment", "Payment"), DataPropertyName = "PaymentMethod", Width = 110 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = LocaleService.T("transactions.colStatus", "Status"), DataPropertyName = "Status", Width = 110 });
        _grid.SelectionChanged += (s, e) => { if (!_loading) LoadSelected(); };
        _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) LoadSelected(); };
        _split.Panel1.Controls.Add(_grid);

        Panel detail = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        TableLayoutPanel detailLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        detailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        detailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));

        Panel left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 12, 0) };
        _detailHeader.Dock = DockStyle.Top; _detailHeader.Height = 30;
        _detailMeta.Dock = DockStyle.Top; _detailMeta.Height = 22;
        Theme.StyleGrid(_items);
        _items.Dock = DockStyle.Fill; _items.ReadOnly = true; _items.AutoGenerateColumns = false;
        _items.RowTemplate.Height = 30; _items.ColumnHeadersHeight = 34;
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("transactions.itemColItem", "Item"), DataPropertyName = "ProductName", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("transactions.itemColQty", "Qty"), DataPropertyName = "Quantity", Width = 55, DefaultCellStyle = RightAlign() });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("transactions.itemColPrice", "Price"), DataPropertyName = "UnitPrice", Width = 90, DefaultCellStyle = MoneyCell() });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("transactions.itemColLine", "Line"), DataPropertyName = "LineTotal", Width = 90, DefaultCellStyle = MoneyCell() });
        // Dock order: Fill first, then Top controls front-to-back (Header frontmost)
        left.Controls.Add(_items);
        left.Controls.Add(_detailMeta);
        left.Controls.Add(_detailHeader);
        _detailHeader.BringToFront();
        _detailMeta.BringToFront();
        _detailHeader.BringToFront();

        Panel right = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(12) };
        _detailTotals.Dock = DockStyle.Fill; _detailTotals.AutoSize = false;
        right.Controls.Add(_detailTotals);

        detailLayout.Controls.Add(left, 0, 0);
        detailLayout.Controls.Add(right, 1, 0);
        detail.Controls.Add(detailLayout);
        _split.Panel2.Controls.Add(detail);
        return _split;
    }

    private static DataGridViewCellStyle RightAlign() => new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight };
    private static DataGridViewCellStyle MoneyCell() => new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight };

    private Control BuildFooter()
    {
        Panel f = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 0, 16, 0), Margin = Padding.Empty };
        f.Controls.Add(_count);
        return f;
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); ApplySplit(); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); ApplySplit(); }
    private void ApplySplit()
    {
        if (_split == null || !_split.IsHandleCreated) return;
        try
        {
            _split.Panel1MinSize = 0; _split.Panel2MinSize = 0;
            if (_split.Orientation == Orientation.Horizontal)
            {
                if (_split.Height <= 0) return;
                int max = Math.Max(0, _split.Height - _split.SplitterWidth - 220);
                int safe = Math.Max(140, Math.Min(_pendingSplit, max));
                if (max > 140) _split.SplitterDistance = safe;
            }
            else
            {
                if (_split.Width <= 0) return;
                int max = Math.Max(0, _split.Width - _split.SplitterWidth - 320);
                int safe = Math.Max(100, Math.Min(_pendingSplit, max));
                if (max > 100) _split.SplitterDistance = safe;
            }
        }
        catch { }
    }

    public void ApplyFilter()
    {
        DateTime from = _from.Value.Date;
        DateTime to = _to.Value.Date.AddDays(1).AddTicks(-1);
        string search = (_search.Text ?? "").Trim();
        _loading = true;
        try
        {
            DataTable table = Database.Query(@"SELECT s.Id, s.InvoiceNo, s.SaleDate, IFNULL(c.Name,'Walk-in') AS CustomerName, s.Cashier,
                                                      (SELECT COUNT(*) FROM SaleItems si WHERE si.SaleId=s.Id) AS ItemCount,
                                                      s.Total, s.PaymentMethod, s.Status, IFNULL(s.RefundedTotal,0) AS RefundedTotal
                                               FROM Sales s LEFT JOIN Customers c ON c.Id=s.CustomerId
                                               WHERE s.SaleDate BETWEEN @from AND @to
                                                 AND (@q='' OR s.InvoiceNo LIKE @like OR IFNULL(c.Name,'') LIKE @like OR CAST(s.Total AS TEXT) LIKE @like)
                                               ORDER BY s.SaleDate DESC LIMIT 500", cmd =>
            {
                cmd.Parameters.AddWithValue("@from", from.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@to", to.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@q", search);
                cmd.Parameters.AddWithValue("@like", "%" + search + "%");
            });
            _grid.DataSource = table;
            decimal total = 0m, refunded = 0m;
            foreach (DataRow r in table.Rows) { total += Convert.ToDecimal(r["Total"]); refunded += Convert.ToDecimal(r["RefundedTotal"]); }
            _salesLbl.Text = table.Rows.Count.ToString();
            _totalLbl.Text = Theme.Money(total);
            _refundLbl.Text = Theme.Money(refunded);
            _count.Text = string.Format(LocaleService.T("transactions.transactionCount", "{0} transaction(s)"), table.Rows.Count);
        }
        finally { _loading = false; }

        if (_grid.Rows.Count > 0) { _grid.Rows[0].Selected = true; LoadSelected(); }
        else ClearDetail();
    }

    private object GetCell(DataGridViewRow row, params string[] names)
    {
        foreach (string name in names)
        {
            if (_grid.Columns.Contains(name) && row.Cells[name]?.Value != null && row.Cells[name].Value != DBNull.Value)
                return row.Cells[name].Value;
        }
        return null;
    }

    private void LoadSelected()
    {
        if (_loading) return;
        DataGridViewRow current = _grid.CurrentRow;
        if (current == null) { ClearDetail(); return; }

        object idObj = GetCell(current, "Id");
        if (idObj == null) { ClearDetail(); return; }
        _selectedSaleId = Convert.ToInt64(idObj);
        object inv = GetCell(current, "InvoiceNo", "Invoice", "SaleNo");
        _selectedInvoice = Convert.ToString(inv ?? "");

        DataTable sale = Database.Query("SELECT s.*, IFNULL(c.Name,'Walk-in') AS CustomerName FROM Sales s LEFT JOIN Customers c ON c.Id=s.CustomerId WHERE s.Id=@id", c => c.Parameters.AddWithValue("@id", _selectedSaleId));
        if (sale.Rows.Count == 0) { ClearDetail(); return; }
        DataRow row = sale.Rows[0];

        object Get(string name)
        {
            if (!row.Table.Columns.Contains(name)) return null;
            object v = row[name];
            return v == DBNull.Value ? null : v;
        }
        decimal GetDec(params string[] names)
        {
            foreach (string n in names)
            {
                object v = Get(n);
                if (v != null && decimal.TryParse(Convert.ToString(v), out decimal d)) return d;
            }
            return 0m;
        }
        string GetStr(params string[] names)
        {
            foreach (string n in names)
            {
                object v = Get(n);
                if (v != null) return Convert.ToString(v);
            }
            return "";
        }
        DateTime GetDate(params string[] names)
        {
            foreach (string n in names)
            {
                object v = Get(n);
                if (v != null && DateTime.TryParse(Convert.ToString(v), out DateTime dt)) return dt;
            }
            return DateTime.MinValue;
        }

        string invoice = GetStr("InvoiceNo", "Invoice", "SaleNo");
        DateTime date = GetDate("SaleDate", "CreatedAt", "Date");
        string customer = GetStr("CustomerName", "Customer");
        string cashier = GetStr("Cashier", "CashierName");
        string status = GetStr("Status");

        _detailHeader.Text = string.IsNullOrWhiteSpace(invoice) ? _selectedInvoice : invoice;
        _detailMeta.Text = $"{(date == DateTime.MinValue ? "" : date.ToString("dd MMM yyyy HH:mm"))}   |   {(string.IsNullOrWhiteSpace(customer) ? LocaleService.T("transactions.walkIn", "Walk-in") : customer)}   |   {cashier}   |   {status}";

        DataTable items = Database.Query("SELECT ProductName, Quantity, UnitPrice, LineTotal FROM SaleItems WHERE SaleId=@id ORDER BY Id", c => c.Parameters.AddWithValue("@id", _selectedSaleId));
        _items.DataSource = items;

        decimal subtotal = GetDec("Subtotal", "SubTotal");
        decimal discount = GetDec("DiscountTotal", "Discount", "DiscountAmount");
        decimal tax = GetDec("TaxTotal", "Tax", "TaxAmount");
        decimal deposit = GetDec("DepositTotal", "Deposit");
        decimal total = GetDec("Total", "GrandTotal", "Amount");
        decimal refundedAmt = GetDec("RefundedTotal", "RefundTotal", "RefundAmount");
        _detailTotals.Text = $"{LocaleService.T("transactions.subtotal", "Subtotal")}: {Theme.Money(subtotal)}\n{LocaleService.T("transactions.discount", "Discount")}: {Theme.Money(discount)}\n{LocaleService.T("transactions.tax", "Tax")}: {Theme.Money(tax)}   {LocaleService.T("transactions.deposit", "Deposit")}: {Theme.Money(deposit)}\n{LocaleService.T("transactions.total", "Total")}: {Theme.Money(total)}   {LocaleService.T("transactions.refunded", "Refunded")}: {Theme.Money(refundedAmt)}";
    }

    private void ClearDetail()
    {
        _selectedSaleId = 0; _selectedInvoice = string.Empty;
        _detailHeader.Text = LocaleService.T("transactions.selectTransaction", "Select a transaction");
        _detailMeta.Text = LocaleService.T("transactions.saleDetailsHere", "Sale details appear here");
        _detailTotals.Text = "";
        _items.DataSource = null;
    }

    private void ReprintSelected()
    {
        if (_selectedSaleId <= 0 || string.IsNullOrWhiteSpace(_selectedInvoice)) { MessageBox.Show(LocaleService.T("transactions.selectSaleFirst", "Select a sale first."), LocaleService.T("transactions.receipt", "Receipt"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using ReceiptForm form = new ReceiptForm(_selectedInvoice);
        form.ShowDialog(this);
        AuditService.Log("Sale", _selectedSaleId.ToString(), "ReprintReceipt", AppSession.CashierName);
    }

    private void RefundSelected()
    {
        if (_selectedSaleId <= 0) { MessageBox.Show(LocaleService.T("transactions.selectSaleFirst", "Select a sale first."), LocaleService.T("transactions.refund", "Refund"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (!AppSession.IsAdmin) { MessageBox.Show(LocaleService.T("transactions.managerApprovalRequired", "Manager/Admin approval required for refunds."), LocaleService.T("transactions.refund", "Refund"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        using RefundForm form = new RefundForm(_selectedSaleId, _selectedInvoice ?? "");
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            ApplyFilter();
            DialogResult ex = MessageBox.Show(string.Format(LocaleService.T("transactions.refundCompletedPrompt", "Refund completed: {0}\n\nOpen POS for exchange/replacement sale?"), form.RefundNo), LocaleService.T("transactions.refundExchange", "Refund / Exchange"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ex == DialogResult.Yes)
                MainForm.Current?.OpenChild<POSForm>();
        }
    }
}