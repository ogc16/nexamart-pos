using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public sealed class ReportsForm : Form
{
    private readonly TreeView _tree = Theme.CreateTree();
    private readonly DataGridView _grid = new DataGridView();
    private readonly Label _title = Theme.Heading("Report Center");
    private readonly Label _summary = Theme.Caption("Choose a report from the navigation tree");
    private readonly DateTimePicker _from = new DateTimePicker
    {
        Font = Theme.UiFont,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd MMM yyyy",
        Width = 140
    };
    private readonly DateTimePicker _to = new DateTimePicker
    {
        Font = Theme.UiFont,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd MMM yyyy",
        Width = 140
    };
    private DataTable _reportTable = new DataTable();
    private string _currentKey = "sales_week";
    private bool _loading;
    private int _printRow;

    public ReportsForm()
    {
        Text = "Report Center";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        _tree.SelectedNode = FindNode("sales_week");
        RunReport("sales_week");
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildReportList(), 0, 0);
        root.Controls.Add(BuildReportContent(), 1, 0);
        Controls.Add(root);
    }

    private Panel BuildReportList()
    {
        Panel panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Margin = Padding.Empty
        };
        Panel header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 48,
            BackColor = Theme.Paper,
            Padding = new Padding(16, 14, 10, 0)
        };
        header.Controls.Add(new Label
        {
            Text = "REPORT LIST",
            Font = Theme.SectionFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        });

        TreeNode sales = _tree.Nodes.Add("sales", "Sales", "sale", "sale");
        sales.Nodes.Add("sales_today", "Today by Payment", "clock", "clock");
        sales.Nodes.Add("sales_week", "Last 7 Days", "report", "report");
        sales.Nodes.Add("sales_customers", "Top Customers", "customer", "customer");
        sales.Nodes.Add("sales_z", "Daily Sales Summary / Z-Report", "receipt", "receipt");
        sales.Nodes.Add("sales_profit", "Profit Report", "report", "report");

        TreeNode products = _tree.Nodes.Add("products", "Products", "product", "product");
        products.Nodes.Add("products_top", "Top Sellers", "sale", "sale");
        products.Nodes.Add("products_low", "Low Stock", "restock", "restock");

        TreeNode inventory = _tree.Nodes.Add("inventory", "Inventory", "home", "home");
        inventory.Nodes.Add("inventory_value", "Stock Value by Category", "report", "report");

        _tree.Dock = DockStyle.Fill;
        _tree.BorderStyle = BorderStyle.None;
        _tree.ExpandAll();
        _tree.AfterSelect += (s, e) =>
        {
            if (string.IsNullOrWhiteSpace(e.Node.Name) || e.Node.Name == "sales" ||
                e.Node.Name == "products" || e.Node.Name == "inventory") return;
            RunReport(e.Node.Name);
        };

        panel.Controls.Add(_tree);
        panel.Controls.Add(header);
        return panel;
    }

    private Panel BuildReportContent()
    {
        Panel outer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background,
            Padding = new Padding(18, 16, 18, 16),
            Margin = Padding.Empty
        };
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(16, 14, 16, 14);

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _title.Dock = DockStyle.Fill;
        _title.Margin = Padding.Empty;
        layout.Controls.Add(_title, 0, 0);
        layout.Controls.Add(BuildToolbar(), 0, 1);
        _summary.Dock = DockStyle.Fill;
        _summary.Margin = Padding.Empty;
        layout.Controls.Add(_summary, 0, 2);

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = Padding.Empty;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _grid.RowTemplate.Height = 32;
        _grid.ColumnHeadersHeight = 34;
        _grid.CellFormatting += GridCellFormatting;
        _grid.RowPrePaint += GridRowPrePaint;
        layout.Controls.Add(_grid, 0, 3);

        card.Controls.Add(layout);
        outer.Controls.Add(card);
        return outer;
    }

    private FlowLayoutPanel BuildToolbar()
    {
        FlowLayoutPanel toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        toolbar.Controls.Add(new Label
        {
            Text = "Date range",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Margin = new Padding(0, 13, 8, 0)
        });
        _from.Value = DateTime.Today.AddDays(-6);
        _to.Value = DateTime.Today;
        _from.ValueChanged += (s, e) => { if (!_loading) RunReport(_currentKey); };
        _to.ValueChanged += (s, e) => { if (!_loading) RunReport(_currentKey); };
        toolbar.Controls.Add(_from);
        toolbar.Controls.Add(new Label
        {
            Text = "to",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Margin = new Padding(8, 13, 8, 0)
        });
        toolbar.Controls.Add(_to);

        Button export = Theme.ActionButton("Export Excel", "report");
        export.AutoSize = false;
        export.Size = new Size(130, 34);
        export.Margin = new Padding(16, 5, 8, 0);
        export.Click += (s, e) => ExportCsv();
        toolbar.Controls.Add(export);

        Button print = Theme.ActionButton("Print", "receipt", true);
        print.AutoSize = false;
        print.Size = new Size(110, 34);
        print.Margin = new Padding(0, 5, 0, 0);
        print.Click += (s, e) => PrintReport();
        toolbar.Controls.Add(print);
        return toolbar;
    }

    private TreeNode FindNode(string key)
    {
        foreach (TreeNode parent in _tree.Nodes)
        {
            foreach (TreeNode child in parent.Nodes)
                if (child.Name == key) return child;
        }
        return null;
    }

    public void SelectDefaultReport()
    {
        RunReport("sales_week");
    }

    private void RunReport(string key)
    {
        _currentKey = key;
        _loading = true;
        _from.Value = DateTime.Today.AddDays(-6);
        _to.Value = DateTime.Today;
        _loading = false;

        string from = _from.Value.Date.ToString("yyyy-MM-dd");
        string to = _to.Value.Date.ToString("yyyy-MM-dd");

        switch (key)
        {
            case "sales_today":
                _title.Text = "Today's Sales by Payment";
                _reportTable = Database.Query(@"SELECT PaymentMethod AS 'Payment Method', COUNT(*) AS Transactions,
                                                SUM(Total) AS 'Total Amount'
                                                FROM Sales WHERE date(SaleDate) BETWEEN @from AND @to
                                                GROUP BY PaymentMethod ORDER BY 'Total Amount' DESC",
                    cmd => AddDates(cmd, from, to));
                AddTotalRow(_reportTable, 2);
                break;
            case "sales_week":
                _title.Text = "Last 7 Days";
                _reportTable = Database.Query(@"SELECT date(SaleDate) AS Date, COUNT(*) AS Transactions,
                                                SUM(Total) AS 'Total Amount'
                                                FROM Sales WHERE date(SaleDate) BETWEEN @from AND @to
                                                GROUP BY date(SaleDate) ORDER BY Date DESC",
                    cmd => AddDates(cmd, from, to));
                AddTotalRow(_reportTable, 2);
                break;
            case "sales_customers":
                _title.Text = "Top Customers";
                _reportTable = Database.Query(@"SELECT c.Name AS Customer, COUNT(s.Id) AS Sales,
                                                IFNULL(SUM(s.Total), 0) AS 'Total Amount'
                                                FROM Customers c LEFT JOIN Sales s ON s.CustomerId = c.Id
                                                WHERE s.Id IS NULL OR date(s.SaleDate) BETWEEN @from AND @to
                                                GROUP BY c.Id ORDER BY 'Total Amount' DESC LIMIT 20",
                    cmd => AddDates(cmd, from, to));
                AddTotalRow(_reportTable, 2);
                break;
            case "sales_z":
                BuildZReport(from, to);
                break;
            case "sales_profit":
                _title.Text = "Profit Report";
                _reportTable = Database.Query(@"SELECT i.ProductName AS Product, SUM(i.Quantity) AS 'Qty Sold',
                                                SUM(i.LineTotal) AS Revenue, SUM(i.Quantity * p.Cost) AS Cost,
                                                SUM(i.LineTotal) - SUM(i.Quantity * p.Cost) AS Profit
                                                FROM SaleItems i
                                                JOIN Sales s ON s.Id = i.SaleId
                                                JOIN Products p ON p.Id = i.ProductId
                                                WHERE date(s.SaleDate) BETWEEN @from AND @to
                                                GROUP BY i.ProductId ORDER BY Profit DESC",
                    cmd => AddDates(cmd, from, to));
                AddTotalRow(_reportTable, 2, 3, 4);
                break;
            case "products_top":
                _title.Text = "Top Sellers";
                _reportTable = Database.Query(@"SELECT i.ProductName AS Product, SUM(i.Quantity) AS 'Qty Sold',
                                                SUM(i.LineTotal) AS Revenue
                                                FROM SaleItems i JOIN Sales s ON s.Id = i.SaleId
                                                WHERE date(s.SaleDate) BETWEEN @from AND @to
                                                GROUP BY i.ProductId ORDER BY Revenue DESC LIMIT 20",
                    cmd => AddDates(cmd, from, to));
                AddTotalRow(_reportTable, 2);
                break;
            case "products_low":
                _title.Text = "Low Stock";
                _reportTable = Database.Query(@"SELECT Name AS Product, StockLevel AS Stock,
                                                ReorderLevel AS 'Reorder Level'
                                                FROM Products WHERE StockLevel <= ReorderLevel ORDER BY StockLevel");
                AddTotalRow(_reportTable, 1);
                break;
            case "inventory_value":
                _title.Text = "Stock Value by Category";
                _reportTable = Database.Query(@"SELECT c.Name AS Category, COUNT(p.Id) AS Items,
                                                SUM(p.StockLevel * p.Cost) AS 'Stock Value'
                                                FROM Categories c JOIN Products p ON p.CategoryId = c.Id
                                                GROUP BY c.Id ORDER BY 'Stock Value' DESC");
                AddTotalRow(_reportTable, 1, 2);
                break;
            default:
                _title.Text = "Report Center";
                _reportTable = new DataTable();
                break;
        }

        _grid.DataSource = _reportTable;
        _summary.Text = _from.Value.ToString("dd MMM yyyy") + "  to  " + _to.Value.ToString("dd MMM yyyy") +
                        "   |   " + Math.Max(0, _reportTable.Rows.Count - 1) + " row(s)";
    }

    private void BuildZReport(string from, string to)
    {
        _title.Text = "Daily Sales Summary / Z-Report";
        DataTable table = new DataTable();
        table.Columns.Add("Metric", typeof(string));
        table.Columns.Add("Value", typeof(decimal));

        DataTable sales = Database.Query(@"SELECT IFNULL(SUM(Total), 0) AS Sales,
                                           IFNULL(SUM(CASE WHEN lower(PaymentMethod) = 'cash' THEN Total ELSE 0 END), 0) AS Cash,
                                           IFNULL(SUM(CASE WHEN lower(PaymentMethod) LIKE '%pesa%' THEN Total ELSE 0 END), 0) AS MPesa,
                                           IFNULL(SUM(CASE WHEN lower(PaymentMethod) = 'card' THEN Total ELSE 0 END), 0) AS Card,
                                           COUNT(*) AS Transactions
                                           FROM Sales WHERE date(SaleDate) BETWEEN @from AND @to",
            cmd => AddDates(cmd, from, to));
        DataRow row = sales.Rows[0];
        decimal opening = 5000m;
        decimal refunds = 0m;
        decimal cash = Convert.ToDecimal(row["Cash"]);
        decimal expected = opening + cash - refunds;

        table.Rows.Add("Opening Cash", opening);
        table.Rows.Add("Sales", Convert.ToDecimal(row["Sales"]));
        table.Rows.Add("Cash", cash);
        table.Rows.Add("M-Pesa", Convert.ToDecimal(row["MPesa"]));
        table.Rows.Add("Card", Convert.ToDecimal(row["Card"]));
        table.Rows.Add("Refunds", refunds);
        table.Rows.Add("Expected Cash in Drawer", expected);
        _reportTable = table;
    }

    private static void AddDates(SqliteCommand command, string from, string to)
    {
        command.Parameters.AddWithValue("@from", from);
        command.Parameters.AddWithValue("@to", to);
    }

    private static void AddTotalRow(DataTable table, params int[] columns)
    {
        if (table == null || table.Rows.Count == 0) return;
        DataRow total = table.NewRow();
        total[0] = "TOTAL";
        foreach (int index in columns)
        {
            if (index >= table.Columns.Count) continue;
            decimal sum = 0;
            foreach (DataRow row in table.Rows)
            {
                object value = row[index];
                if (value == null || value == DBNull.Value) continue;
                if (decimal.TryParse(value.ToString(), out decimal number)) sum += number;
            }
            total[index] = sum;
        }
        table.Rows.Add(total);
    }

    private void GridCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value == null || e.Value == DBNull.Value) return;
        string header = _grid.Columns[e.ColumnIndex].HeaderText;
        if (!IsMoneyColumn(header)) return;
        if (decimal.TryParse(e.Value.ToString(), out decimal value))
            e.Value = Theme.Money(value);
        _grid.Columns[e.ColumnIndex].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
    }

    private static bool IsMoneyColumn(string header)
    {
        return header.Contains("Amount") || header.Contains("Revenue") || header.Contains("Cost") ||
               header.Contains("Profit") || header.Contains("Value") || header == "Value";
    }

    private void GridRowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
        DataGridViewCell first = _grid.Rows[e.RowIndex].Cells[0];
        if (first.Value != null && string.Equals(first.Value.ToString(), "TOTAL", StringComparison.OrdinalIgnoreCase))
            _grid.Rows[e.RowIndex].DefaultCellStyle.Font = Theme.SectionFont;
    }

    private void ExportCsv()
    {
        using SaveFileDialog dialog = new SaveFileDialog
        {
            Filter = "CSV file (*.csv)|*.csv",
            FileName = _currentKey + "_" + DateTime.Today.ToString("yyyyMMdd") + ".csv"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        using StreamWriter writer = new StreamWriter(dialog.FileName, false);
        writer.WriteLine(string.Join(",", _reportTable.Columns.Cast<DataColumn>().Select(c => Quote(c.ColumnName))));
        foreach (DataRow row in _reportTable.Rows)
            writer.WriteLine(string.Join(",", row.ItemArray.Select(v => Quote(v == DBNull.Value ? string.Empty : v.ToString()))));
        MessageBox.Show("Report exported to CSV.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static string Quote(string value)
    {
        return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
    }

    private void PrintReport()
    {
        using PrintDocument document = new PrintDocument();
        document.PrintPage += PrintPage;
        using PrintPreviewDialog preview = new PrintPreviewDialog { Document = document, WindowState = FormWindowState.Maximized };
        preview.ShowDialog(this);
    }

    private void PrintPage(object sender, PrintPageEventArgs e)
    {
        using Font font = Theme.Sans(9F);
        using Font bold = Theme.Sans(10F, FontStyle.Bold);
        int y = e.MarginBounds.Top;
        e.Graphics.DrawString(_title.Text, bold, Brushes.Black, e.MarginBounds.Left, y);
        y += 28;
        e.Graphics.DrawString(_summary.Text, font, Brushes.Black, e.MarginBounds.Left, y);
        y += 24;

        for (int c = 0; c < _grid.Columns.Count; c++)
        {
            int x = e.MarginBounds.Left + _grid.Columns[c].Width;
            e.Graphics.DrawString(_grid.Columns[c].HeaderText, bold, Brushes.Black, x, y);
        }
        y += 22;

        while (_printRow < _reportTable.Rows.Count && y < e.MarginBounds.Bottom - 24)
        {
            DataRow row = _reportTable.Rows[_printRow];
            int x = e.MarginBounds.Left;
            for (int c = 0; c < _reportTable.Columns.Count; c++)
            {
                string text = row[c] == DBNull.Value ? string.Empty : row[c].ToString();
                if (IsMoneyColumn(_reportTable.Columns[c].ColumnName) && decimal.TryParse(text, out decimal money))
                    text = Theme.Money(money);
                e.Graphics.DrawString(text, font, Brushes.Black, x, y);
                x += Math.Max(90, _grid.Columns[c].Width);
            }
            y += 22;
            _printRow++;
        }
        e.HasMorePages = _printRow < _reportTable.Rows.Count;
        if (!e.HasMorePages) _printRow = 0;
    }
}
