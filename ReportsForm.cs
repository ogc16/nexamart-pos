using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class ReportsForm : Form
{
    private readonly TreeView _tree = Theme.CreateTree();
    private readonly DataGridView _grid = new DataGridView();
    private readonly Label _title = new Label { Text = LocaleService.T("reports.title", "Report Center"), Font = Theme.Sans(14F, FontStyle.Bold), ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 30 };
    private readonly Label _summary = new Label { Text = LocaleService.T("reports.choose_report", "Choose a report from the navigation tree"), Font = Theme.SmallFont, ForeColor = Theme.Muted, Dock = DockStyle.Top, Height = 22 };
    private readonly DateTimePicker _from = new DateTimePicker { Font = Theme.UiFont, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Width = 130 };
    private readonly DateTimePicker _to = new DateTimePicker { Font = Theme.UiFont, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Width = 130 };
    private readonly Label _status = new Label { Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _reportsLbl = Stat("0", LocaleService.T("reports.stat.reports", "Reports"));
    private readonly Label _rowsLbl = Stat("0", LocaleService.T("reports.stat.rows", "Rows"));
    private readonly Label _periodLbl = Stat(LocaleService.T("reports.period.initial", "This month"), LocaleService.T("reports.stat.period", "Period"));
    private SplitContainer _split;
    private int _pendingSplit = 340;
    private DataTable _reportTable = new DataTable();
    private string _reportName = LocaleService.T("reports.default_name", "Report");
    private string _reportKey = "Report";
    private int _printRowIndex;

    public ReportsForm()
    {
        Text = LocaleService.T("reports.title", "Report Center");
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        DateTime today = DateTime.Today;
        _from.Value = new DateTime(today.Year, today.Month, 1);
        _to.Value = today;
        BuildTree();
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

    private static Panel StatCard(Label value, string caption, Color accent)
    {
        Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12, 8, 12, 8) };
        TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        Panel bar = new Panel { Dock = DockStyle.Fill, BackColor = accent, Margin = new Padding(0, 2, 8, 2) };
        Label cap = new Label { Text = caption, Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.TopLeft, Margin = Padding.Empty };
        value.Dock = DockStyle.Fill; value.AutoSize = false; value.TextAlign = ContentAlignment.BottomLeft; value.Margin = Padding.Empty;
        layout.SetRowSpan(bar, 2);
        layout.Controls.Add(bar, 0, 0);
        layout.Controls.Add(value, 1, 0);
        layout.Controls.Add(cap, 1, 1);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildStats()
    {
        _periodLbl.Font = Theme.Sans(12F, FontStyle.Bold);
        TableLayoutPanel panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(16, 12, 16, 0), Margin = Padding.Empty };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
        panel.Controls.Add(StatCard(_reportsLbl, LocaleService.T("reports.stat.reports", "Reports"), Theme.Primary), 0, 0);
        panel.Controls.Add(StatCard(_rowsLbl, LocaleService.T("reports.stat.rows", "Rows"), Theme.Success), 1, 0);
        panel.Controls.Add(StatCard(_periodLbl, LocaleService.T("reports.stat.period", "Period"), Theme.Warning), 2, 0);
        return panel;
    }

    private Control BuildToolbar()
    {
        Panel bar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 10, 16, 10), Margin = new Padding(16, 0, 16, 12) };
        TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 9, RowCount = 1, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));

        Label fromL = Cap(LocaleService.T("reports.from", "From"));
        Label toL = Cap(LocaleService.T("reports.to", "To"));
        _from.Dock = DockStyle.Fill; _from.Margin = new Padding(0, 4, 8, 4);
        _to.Dock = DockStyle.Fill; _to.Margin = new Padding(0, 4, 8, 4);

        Button run = MkBtn(LocaleService.T("reports.run", "Run"), true); run.Click += (s, e) => RunSelectedReport();
        Button print = MkBtn(LocaleService.T("reports.print", "Print"), false); print.Click += (s, e) => PrintReport();
        Button excel = MkBtn(LocaleService.T("reports.csv", "CSV"), false); excel.Click += (s, e) => ExportDelimited(',', LocaleService.T("reports.csv_filter", "CSV Files (*.csv)|*.csv"), "csv");
        Button pdf = MkBtn(LocaleService.T("reports.pdf", "PDF"), false); pdf.Click += (s, e) => ExportPdf();

        layout.Controls.Add(fromL, 0, 0); layout.Controls.Add(_from, 1, 0);
        layout.Controls.Add(toL, 2, 0); layout.Controls.Add(_to, 3, 0);
        layout.Controls.Add(run, 5, 0); layout.Controls.Add(print, 6, 0);
        layout.Controls.Add(excel, 7, 0); layout.Controls.Add(pdf, 8, 0);
        bar.Controls.Add(layout);
        return bar;
    }

    private static Label Cap(string text) => new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Muted, Font = Theme.SmallFont, Margin = Padding.Empty };
    private static Button MkBtn(string text, bool primary) { Button b = Theme.ActionButton(text, primary ? "report" : "product", primary); b.Image = null; b.Padding = new Padding(4); b.TextAlign = ContentAlignment.MiddleCenter; b.Dock = DockStyle.Fill; b.AutoSize = false; b.MinimumSize = Size.Empty; b.Margin = new Padding(0, 2, 6, 2); return b; }

    private Control BuildBody()
    {
        _split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterWidth = 16, BackColor = Theme.Background, Margin = new Padding(16, 0, 16, 0) };
        _split.Panel1MinSize = 0; _split.Panel2MinSize = 0;
        _split.Panel1.BackColor = Color.White; _split.Panel1.Padding = new Padding(14);
        _split.Panel2.BackColor = Color.White; _split.Panel2.Padding = new Padding(14);
        _split.Panel1.Controls.Add(BuildNav());
        _split.Panel2.Controls.Add(BuildWorkspace());
        return _split;
    }

    private Control BuildNav()
    {
        TableLayoutPanel nav = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
        nav.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        nav.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        nav.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Label heading = new Label { Text = LocaleService.T("reports.nav.heading", "REPORT NAVIGATION"), Font = Theme.SectionFont, ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        Label sub = new Label { Text = LocaleService.T("reports.nav.sub", "Select a report category and item"), Font = Theme.SmallFont, ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        _tree.Dock = DockStyle.Fill;
        _tree.BorderStyle = BorderStyle.None;
        _tree.Margin = new Padding(0, 8, 0, 0);
        _tree.AfterSelect += (s, e) => RunSelectedReport();
        nav.Controls.Add(heading, 0, 0);
        nav.Controls.Add(sub, 0, 1);
        nav.Controls.Add(_tree, 0, 2);
        return nav;
    }

    private Control BuildWorkspace()
    {
        TableLayoutPanel workspace = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _title.Dock = DockStyle.Fill; _title.TextAlign = ContentAlignment.MiddleLeft;
        _summary.Dock = DockStyle.Fill; _summary.TextAlign = ContentAlignment.MiddleLeft;
        workspace.Controls.Add(_title, 0, 0);
        workspace.Controls.Add(_summary, 0, 1);
        workspace.Controls.Add(BuildGridHost(), 0, 2);
        return workspace;
    }

    private Control BuildGridHost()
    {
        Panel host = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0, 8, 0, 0), Margin = Padding.Empty };
        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AutoGenerateColumns = true;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        _grid.RowTemplate.Height = 32; _grid.ColumnHeadersHeight = 34;
        host.Controls.Add(_grid);
        return host;
    }

    private Control BuildFooter()
    {
        Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 0, 16, 0), Margin = Padding.Empty };
        TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        Label live = new Label { Text = LocaleService.T("reports.live_database", "LIVE DATABASE"), Dock = DockStyle.Fill, Font = Theme.TinyFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleRight };
        layout.Controls.Add(_status, 0, 0);
        layout.Controls.Add(live, 1, 0);
        footer.Controls.Add(layout);
        return footer;
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); ApplySplit(); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); ApplySplit(); }

    private void ApplySplit()
    {
        if (_split == null || !_split.IsHandleCreated) return;
        try
        {
            _split.Panel1MinSize = 0; _split.Panel2MinSize = 0;
            if (_split.Width <= 0) return;
            int max = Math.Max(0, _split.Width - _split.SplitterWidth - 400);
            int safe = Math.Max(240, Math.Min(_pendingSplit, max));
            if (max > 240) _split.SplitterDistance = safe;
        }
        catch { }
    }

    private void BuildTree()
    {
        _tree.Nodes.Clear();
        _tree.Nodes.Add(MakeNode("Sales Reports", "reports.cat.sales", "report",
            ("Daily Sales Summary", "reports.item.daily_sales_summary"),
            ("Monthly Sales Summary", "reports.item.monthly_sales_summary"),
            ("Sales by Cashier", "reports.item.sales_by_cashier"),
            ("Sales by Payment Method", "reports.item.sales_by_payment_method")));
        _tree.Nodes.Add(MakeNode("Inventory Reports", "reports.cat.inventory", "inventory",
            ("Current Stock Levels", "reports.item.current_stock_levels"),
            ("Low Stock Items", "reports.item.low_stock_items"),
            ("Stock Movement History", "reports.item.stock_movement_history"),
            ("Inventory Valuation", "reports.item.inventory_valuation")));
        _tree.Nodes.Add(MakeNode("Product Reports", "reports.cat.products", "product",
            ("Top Selling Products", "reports.item.top_selling_products"),
            ("Product Sales by Period", "reports.item.product_sales_by_period")));
        _tree.Nodes.Add(MakeNode("Customer Reports", "reports.cat.customers", "customers",
            ("Customer Purchase History", "reports.item.customer_purchase_history"),
            ("Top Customers", "reports.item.top_customers")));
        _tree.ExpandAll();
        _reportsLbl.Text = _tree.Nodes.Cast<TreeNode>().Sum(node => node.Nodes.Count).ToString();
        _periodLbl.Text = _from.Value.ToString("dd MMM") + " - " + _to.Value.ToString("dd MMM");
        if (_tree.Nodes.Count > 0 && _tree.Nodes[0].Nodes.Count > 0) _tree.SelectedNode = _tree.Nodes[0].Nodes[0];
    }

    private static TreeNode MakeNode(string title, string titleKey, string icon, params (string key, string textKey)[] children)
    {
        TreeNode node = new TreeNode(LocaleService.T(titleKey, title)) { Tag = title, NodeFont = Theme.SectionFont, ImageKey = icon, SelectedImageKey = icon };
        foreach ((string key, string textKey) in children)
            node.Nodes.Add(new TreeNode(LocaleService.T(textKey, key)) { Tag = key, ImageKey = icon, SelectedImageKey = icon });
        return node;
    }

    private void RunSelectedReport()
    {
        if (_tree.SelectedNode == null || _tree.SelectedNode.Parent == null) return;
        _reportKey = _tree.SelectedNode.Tag as string ?? _tree.SelectedNode.Text;
        _reportName = _tree.SelectedNode.Text;
        _title.Text = _reportName;
        DateTime from = _from.Value.Date;
        DateTime to = _to.Value.Date.AddDays(1).AddTicks(-1);

        try
        {
            _reportTable = _reportKey switch
            {
                "Daily Sales Summary" => Report(@"
                    SELECT date(SaleDate) AS Day, COUNT(*) AS Transactions,
                           IFNULL(SUM(Subtotal),0) AS Subtotal, IFNULL(SUM(Discount),0) AS Discount,
                           IFNULL(SUM(Tax),0) AS Tax, IFNULL(SUM(Total),0) AS Total
                    FROM Sales WHERE SaleDate BETWEEN @from AND @to AND Status <> 'Refunded'
                    GROUP BY date(SaleDate) ORDER BY Day DESC", from, to),
                "Monthly Sales Summary" => Report(@"
                    SELECT strftime('%Y-%m', SaleDate) AS Month, COUNT(*) AS Transactions,
                           IFNULL(SUM(Total),0) AS Total, IFNULL(SUM(Tax),0) AS Tax
                    FROM Sales WHERE SaleDate BETWEEN @from AND @to AND Status <> 'Refunded'
                    GROUP BY strftime('%Y-%m', SaleDate) ORDER BY Month DESC", from, to),
                "Sales by Cashier" => Report(@"
                    SELECT Cashier, COUNT(*) AS Transactions, IFNULL(SUM(Total),0) AS Total
                    FROM Sales WHERE SaleDate BETWEEN @from AND @to AND Status <> 'Refunded'
                    GROUP BY Cashier ORDER BY Total DESC", from, to),
                "Sales by Payment Method" => Report(@"
                    SELECT p.Method, COUNT(*) AS Payments, IFNULL(SUM(p.Amount),0) AS Amount
                    FROM Payments p JOIN Sales s ON s.Id=p.SaleId
                    WHERE s.SaleDate BETWEEN @from AND @to AND s.Status <> 'Refunded'
                    GROUP BY p.Method ORDER BY Amount DESC", from, to),
                "Current Stock Levels" => Report(@"
                    SELECT p.Name, p.Sku, IFNULL(c.Name,'') AS Category, p.StockLevel, p.ReorderLevel, p.Cost, p.Price,
                           (p.Cost * p.StockLevel) AS StockValue
                    FROM Products p LEFT JOIN Categories c ON c.Id=p.CategoryId
                    ORDER BY p.Name", from, to, false),
                "Low Stock Items" => Report(@"
                    SELECT p.Name, p.Sku, p.StockLevel, p.ReorderLevel, IFNULL(c.Name,'') AS Category
                    FROM Products p LEFT JOIN Categories c ON c.Id=p.CategoryId
                    WHERE p.StockLevel <= p.ReorderLevel ORDER BY p.StockLevel ASC, p.Name", from, to, false),
                "Stock Movement History" => Report(@"
                    SELECT m.CreatedAt, p.Name AS Product, m.Change, m.Reason, m.Reference
                    FROM StockMovements m JOIN Products p ON p.Id=m.ProductId
                    WHERE m.CreatedAt BETWEEN @from AND @to
                    ORDER BY m.CreatedAt DESC LIMIT 500", from, to),
                "Inventory Valuation" => Report(@"
                    SELECT IFNULL(c.Name,'Uncategorized') AS Category, COUNT(*) AS Products,
                           IFNULL(SUM(p.StockLevel),0) AS Units, IFNULL(SUM(p.Cost*p.StockLevel),0) AS CostValue,
                           IFNULL(SUM(p.Price*p.StockLevel),0) AS RetailValue
                    FROM Products p LEFT JOIN Categories c ON c.Id=p.CategoryId
                    GROUP BY IFNULL(c.Name,'Uncategorized') ORDER BY CostValue DESC", from, to, false),
                "Top Selling Products" => Report(@"
                    SELECT si.ProductName, SUM(si.Quantity) AS Qty, IFNULL(SUM(si.LineTotal),0) AS Sales
                    FROM SaleItems si JOIN Sales s ON s.Id=si.SaleId
                    WHERE s.SaleDate BETWEEN @from AND @to AND s.Status <> 'Refunded'
                    GROUP BY si.ProductName ORDER BY Qty DESC LIMIT 50", from, to),
                "Product Sales by Period" => Report(@"
                    SELECT date(s.SaleDate) AS Day, si.ProductName, SUM(si.Quantity) AS Qty, IFNULL(SUM(si.LineTotal),0) AS Sales
                    FROM SaleItems si JOIN Sales s ON s.Id=si.SaleId
                    WHERE s.SaleDate BETWEEN @from AND @to AND s.Status <> 'Refunded'
                    GROUP BY date(s.SaleDate), si.ProductName ORDER BY Day DESC, Sales DESC LIMIT 500", from, to),
                "Customer Purchase History" => Report(@"
                    SELECT IFNULL(c.Name,'Walk-in') AS Customer, COUNT(s.Id) AS Visits, IFNULL(SUM(s.Total),0) AS TotalSpend,
                           MAX(s.SaleDate) AS LastVisit
                    FROM Sales s LEFT JOIN Customers c ON c.Id=s.CustomerId
                    WHERE s.SaleDate BETWEEN @from AND @to AND s.Status <> 'Refunded'
                    GROUP BY IFNULL(c.Name,'Walk-in') ORDER BY TotalSpend DESC", from, to),
                "Top Customers" => Report(@"
                    SELECT IFNULL(c.Name,'Walk-in') AS Customer, IFNULL(SUM(s.Total),0) AS TotalSpend, COUNT(*) AS Transactions
                    FROM Sales s LEFT JOIN Customers c ON c.Id=s.CustomerId
                    WHERE s.SaleDate BETWEEN @from AND @to AND s.Status <> 'Refunded'
                    GROUP BY IFNULL(c.Name,'Walk-in') ORDER BY TotalSpend DESC LIMIT 20", from, to),
                _ => new DataTable()
            };

            _grid.DataSource = _reportTable;
            _summary.Text = string.Format(LocaleService.T("reports.summary.rows", "{0} row(s) | {1} - {2}"), _reportTable.Rows.Count, _from.Value.ToString("dd MMM yyyy"), _to.Value.ToString("dd MMM yyyy"));
            _rowsLbl.Text = _reportTable.Rows.Count.ToString();
            _periodLbl.Text = _from.Value.ToString("dd MMM") + " - " + _to.Value.ToString("dd MMM");
            _status.Text = string.Format(LocaleService.T("reports.status.ready", "Report ready: {0}"), _reportName);
        }
        catch (Exception ex)
        {
            _reportTable = new DataTable();
            _grid.DataSource = _reportTable;
            _summary.Text = LocaleService.T("reports.status.failed", "Report failed");
            _rowsLbl.Text = "0";
            _status.Text = ex.Message;
        }
    }

    private static DataTable Report(string sql, DateTime from, DateTime to, bool withDates = true)
    {
        return Database.Query(sql, cmd =>
        {
            if (!withDates) return;
            cmd.Parameters.AddWithValue("@from", from.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@to", to.ToString("yyyy-MM-dd HH:mm:ss"));
        });
    }

    private void PrintReport()
    {
        if (_reportTable.Rows.Count == 0) { MessageBox.Show(LocaleService.T("reports.msg.run_first", "Run a report first."), LocaleService.T("reports.msg.print_title", "Print"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        _printRowIndex = 0;
        using PrintDocument doc = new PrintDocument();
        doc.DocumentName = _reportName;
        doc.PrintPage += PrintPage;
        using PrintPreviewDialog preview = new PrintPreviewDialog { Document = doc, Width = 1000, Height = 700 };
        preview.ShowDialog(this);
    }

    private void PrintPage(object sender, PrintPageEventArgs e)
    {
        float y = e.MarginBounds.Top;
        using Font h = new Font("Segoe UI", 14, FontStyle.Bold);
        using Font b = Theme.UiFont;
        e.Graphics.DrawString(_reportName, h, Brushes.Black, e.MarginBounds.Left, y); y += 34;
        e.Graphics.DrawString(_summary.Text, b, Brushes.Gray, e.MarginBounds.Left, y); y += 28;
        string[] cols = _reportTable.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray();
        float colW = e.MarginBounds.Width / Math.Max(1, cols.Length);
        for (int i = 0; i < cols.Length; i++) e.Graphics.DrawString(cols[i], Theme.SectionFont, Brushes.Black, e.MarginBounds.Left + i * colW, y);
        y += 24;
        while (_printRowIndex < _reportTable.Rows.Count)
        {
            DataRow row = _reportTable.Rows[_printRowIndex];
            for (int i = 0; i < cols.Length; i++)
                e.Graphics.DrawString(Convert.ToString(row[i]), b, Brushes.Black, new RectangleF(e.MarginBounds.Left + i * colW, y, colW - 6, 20));
            y += 22; _printRowIndex++;
            if (y > e.MarginBounds.Bottom - 30) { e.HasMorePages = true; return; }
        }
        e.HasMorePages = false;
    }

    private void ExportDelimited(char sep, string filter, string ext)
    {
        if (_reportTable.Rows.Count == 0) { MessageBox.Show(LocaleService.T("reports.msg.run_first", "Run a report first."), LocaleService.T("reports.msg.export_title", "Export"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using SaveFileDialog dlg = new SaveFileDialog { Filter = filter, FileName = _reportName.Replace(' ', '_') + "." + ext };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using StreamWriter sw = new StreamWriter(dlg.FileName);
        sw.WriteLine(string.Join(sep, _reportTable.Columns.Cast<DataColumn>().Select(c => Esc(c.ColumnName, sep))));
        foreach (DataRow row in _reportTable.Rows)
            sw.WriteLine(string.Join(sep, row.ItemArray.Select(v => Esc(Convert.ToString(v), sep))));
        _status.Text = string.Format(LocaleService.T("reports.status.exported", "Exported: {0}"), dlg.FileName);
    }
    private static string Esc(string v, char sep)
    {
        v ??= "";
        if (v.Contains(sep) || v.Contains('"') || v.Contains('\n')) return "\"" + v.Replace("\"", "\"\"") + "\"";
        return v;
    }

    private void ExportPdf()
    {
        if (_reportTable.Rows.Count == 0) { MessageBox.Show(LocaleService.T("reports.msg.run_first", "Run a report first."), LocaleService.T("reports.msg.export_pdf_title", "Export PDF"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using SaveFileDialog dlg = new SaveFileDialog { Filter = LocaleService.T("reports.pdf_filter", "PDF Files (*.pdf)|*.pdf"), FileName = _reportName.Replace(' ', '_') + ".pdf" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            string[] cols = _reportTable.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray();
            var lines = new System.Collections.Generic.List<string> { _reportName, _summary.Text, "", string.Join(" | ", cols) };
            foreach (DataRow row in _reportTable.Rows) lines.Add(string.Join(" | ", row.ItemArray.Select(v => Convert.ToString(v))));
            File.WriteAllLines(Path.ChangeExtension(dlg.FileName, ".txt"), lines);
            File.WriteAllText(dlg.FileName, "%PDF-1.4\n% NexaMart report export fallback\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF");
            MessageBox.Show(string.Format(LocaleService.T("reports.msg.pdf_exported", "PDF export created a basic placeholder PDF and a full text export at:\n{0}"), Path.ChangeExtension(dlg.FileName, ".txt")), LocaleService.T("reports.msg.export_pdf_title", "Export PDF"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            _status.Text = string.Format(LocaleService.T("reports.status.exported", "Exported: {0}"), dlg.FileName);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, LocaleService.T("reports.msg.export_pdf_title", "Export PDF"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    public void SelectDefaultReport()
    {
        if (_tree.Nodes.Count > 0 && _tree.Nodes[0].Nodes.Count > 0)
        {
            _tree.SelectedNode = _tree.Nodes[0].Nodes[0];
            _tree.SelectedNode.EnsureVisible();
        }
    }
}