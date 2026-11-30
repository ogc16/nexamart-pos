using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class ReportsForm : Form
{
    private readonly TreeView _tree = Theme.CreateTree();
    private readonly DataGridView _grid = new DataGridView();
    private readonly Label _title = Theme.Heading("Report Center");
    private readonly Label _summary = Theme.Caption("Choose a report from the navigation tree");

    public ReportsForm()
    {
        Text = "Report Center";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
    }

    private void BuildInterface()
    {
        SplitContainer split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 260,
            BackColor = Theme.Border
        };
        split.Panel1.BackColor = Color.White;
        split.Panel2.BackColor = Theme.Background;

        Panel treeHeader = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Color.White, Padding = new Padding(14, 14, 0, 0) };
        treeHeader.Controls.Add(new Label
        {
            Text = "REPORT NAVIGATION",
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Theme.Muted,
            AutoSize = true
        });
        _tree.Dock = DockStyle.Fill;
        _tree.BorderStyle = BorderStyle.None;

        TreeNode sales = _tree.Nodes.Add("sales", "Sales", "sale", "sale");
        sales.Nodes.Add("sales_today", "Today by Payment", "clock", "clock");
        sales.Nodes.Add("sales_week", "Last 7 Days", "report", "report");
        sales.Nodes.Add("sales_customers", "Top Customers", "customer", "customer");

        TreeNode products = _tree.Nodes.Add("products", "Products", "product", "product");
        products.Nodes.Add("products_top", "Top Sellers", "sale", "sale");
        products.Nodes.Add("products_low", "Low Stock", "restock", "restock");

        TreeNode inventory = _tree.Nodes.Add("inventory", "Inventory", "home", "home");
        inventory.Nodes.Add("inventory_value", "Stock Value by Category", "report", "report");

        _tree.AfterSelect += (s, e) => RunReport(e.Node.Name);
        split.Panel1.Controls.Add(treeHeader);
        split.Panel1.Controls.Add(_tree);
        _tree.ExpandAll();

        Panel body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(22, 18, 22, 18), BackColor = Theme.Background };
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        _title.Location = new Point(18, 16);
        _summary.Location = new Point(18, 54);
        Theme.StyleGrid(_grid);
        _grid.Location = new Point(18, 88);
        _grid.Size = new Size(660, 400);
        card.Controls.AddRange(new Control[] { _title, _summary, _grid });
        body.Controls.Add(card);
        split.Panel2.Controls.Add(body);

        Controls.Add(split);
    }

    public void SelectDefaultReport()
    {
        TreeNode node = _tree.Nodes["sales"].Nodes["sales_today"];
        _tree.SelectedNode = node;
        RunReport(node.Name);
    }

    private void RunReport(string key)
    {
        string sql;
        string title;
        string summaryPrefix;

        switch (key)
        {
            case "sales_today":
                title = "Today's Sales by Payment Method";
                summaryPrefix = "Transactions today: ";
                sql = @"SELECT PaymentMethod AS 'Payment Method', COUNT(*) AS Transactions,
                               SUM(Total) AS 'Total Sales'
                        FROM Sales WHERE date(SaleDate) = date('now', 'localtime')
                        GROUP BY PaymentMethod ORDER BY 'Total Sales' DESC";
                break;
            case "sales_week":
                title = "Daily Sales - Last 7 Days";
                summaryPrefix = "Days with sales: ";
                sql = @"SELECT date(SaleDate) AS Date, COUNT(*) AS Transactions, SUM(Total) AS 'Total Sales'
                        FROM Sales WHERE SaleDate >= @from
                        GROUP BY date(SaleDate) ORDER BY Date DESC";
                break;
            case "sales_customers":
                title = "Top Customers by Lifetime Spend";
                summaryPrefix = "Customers listed: ";
                sql = @"SELECT c.Name AS Customer, c.Phone AS Phone, COUNT(s.Id) AS Sales,
                               IFNULL(SUM(s.Total), 0) AS 'Total Spend'
                        FROM Customers c LEFT JOIN Sales s ON s.CustomerId = c.Id
                        GROUP BY c.Id ORDER BY 'Total Spend' DESC LIMIT 20";
                break;
            case "products_top":
                title = "Top Selling Products";
                summaryPrefix = "Products listed: ";
                sql = @"SELECT i.ProductName AS Product, SUM(i.Quantity) AS UnitsSold,
                               SUM(i.LineTotal) AS Revenue
                        FROM SaleItems i GROUP BY i.ProductId ORDER BY Revenue DESC LIMIT 20";
                break;
            case "products_low":
                title = "Low Stock Alert";
                summaryPrefix = "Items needing restock: ";
                sql = @"SELECT Name AS Product, Sku AS SKU, StockLevel AS Stock,
                               ReorderLevel AS 'Reorder At', Price AS 'Unit Price'
                        FROM Products WHERE StockLevel <= ReorderLevel ORDER BY StockLevel";
                break;
            case "inventory_value":
                title = "Stock Value by Category";
                summaryPrefix = "Categories: ";
                sql = @"SELECT c.Name AS Category, COUNT(p.Id) AS Items, SUM(p.StockLevel) AS Units,
                               SUM(p.StockLevel * p.Cost) AS 'Stock Value (Cost)'
                        FROM Categories c JOIN Products p ON p.CategoryId = c.Id
                        GROUP BY c.Id ORDER BY 'Stock Value (Cost)' DESC";
                break;
            default:
                return;
        }

        DataTable table = Database.Query(sql, command =>
        {
            if (key == "sales_week")
                command.Parameters.AddWithValue("@from", DateTime.Today.AddDays(-6).ToString("yyyy-MM-dd"));
        });

        _title.Text = title;
        _grid.DataSource = table;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        int totalColumn = key == "sales_week" || key == "sales_customers" || key == "products_top" || key == "inventory_value"
            ? table.Columns.Count - 1
            : key == "sales_today" ? 2 : -1;
        decimal total = 0;
        if (totalColumn >= 0 && table.Rows.Count > 0)
        {
            foreach (DataRow row in table.Rows) total += Convert.ToDecimal(row[totalColumn]);
        }

        _summary.Text = summaryPrefix + table.Rows.Count +
            (totalColumn >= 0 ? "     |     Combined value: " + Theme.Money(total) : "");
    }
}
