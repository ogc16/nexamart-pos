using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class ProductsForm : Form
{
    private readonly TextBox _search = Theme.SearchBox("Search by name, SKU, or barcode...");
    private readonly ComboBox _category = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 180 };
    private readonly ComboBox _stockFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 140 };
    private readonly DataGridView _grid = new DataGridView();
    private readonly Label _summary = new Label { Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _totalLbl = MakeStat("0", "Products");
    private readonly Label _activeLbl = MakeStat("0", "Active");
    private readonly Label _lowLbl = MakeStat("0", "Low Stock");
    private readonly Label _outLbl = MakeStat("0", "Out of Stock");
    private readonly Label _valueLbl = MakeStat(Theme.Money(0), "Inventory Value");
    private bool _loading;

    public ProductsForm()
    {
        Text = "Products & Inventory";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        LoadFilters();
        LoadProducts();
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Background,
            Padding = new Padding(0),
            Margin = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        root.Controls.Add(BuildStats(), 0, 0);
        root.Controls.Add(BuildToolbar(), 0, 1);
        root.Controls.Add(BuildGrid(), 0, 2);
        root.Controls.Add(BuildFooter(), 0, 3);
        Controls.Add(root);
    }

    private Control BuildStats()
    {
        TableLayoutPanel panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Theme.Background,
            Padding = new Padding(16, 12, 16, 0),
            Margin = Padding.Empty
        };
        for (int i = 0; i < 5; i++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        panel.Controls.Add(StatCard(_totalLbl, Theme.Primary), 0, 0);
        panel.Controls.Add(StatCard(_activeLbl, Theme.Success), 1, 0);
        panel.Controls.Add(StatCard(_lowLbl, Theme.Warning), 2, 0);
        panel.Controls.Add(StatCard(_outLbl, Theme.Danger), 3, 0);
        panel.Controls.Add(StatCard(_valueLbl, Theme.Ink), 4, 0);
        return panel;
    }

    private static Panel StatCard(Label valueLabel, Color accent)
    {
        Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12, 8, 12, 8) };
        Panel bar = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent };
        Label caption = new Label { Text = valueLabel.Tag?.ToString() ?? "", Font = Theme.SmallFont, ForeColor = Theme.Muted, Dock = DockStyle.Bottom, Height = 18, TextAlign = ContentAlignment.MiddleLeft };
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.TextAlign = ContentAlignment.MiddleLeft;
        valueLabel.AutoSize = false;
        card.Controls.Add(valueLabel);
        card.Controls.Add(caption);
        card.Controls.Add(bar);
        return card;
    }

    private static Label MakeStat(string value, string caption)
    {
        return new Label { Text = value, Font = Theme.Sans(16F, FontStyle.Bold), ForeColor = Theme.Ink, Tag = caption, AutoSize = true };
    }

    private Control BuildToolbar()
    {
        Panel toolbar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 10, 16, 10), Margin = new Padding(16, 0, 16, 8) };
        TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));

        _search.Dock = DockStyle.Fill;
        _search.Margin = new Padding(0, 2, 10, 2);
        _search.TextChanged += (s, e) => { if (!_loading) LoadProducts(); };

        _category.Dock = DockStyle.Fill; _category.Margin = new Padding(0, 4, 10, 4);
        _category.SelectedIndexChanged += (s, e) => { if (!_loading) LoadProducts(); };
        _stockFilter.Dock = DockStyle.Fill; _stockFilter.Margin = new Padding(0, 4, 10, 4);
        _stockFilter.SelectedIndexChanged += (s, e) => { if (!_loading) LoadProducts(); };

        Button add = MakeBtn("+ Add Product", true); add.Click += AddProduct;
        Button edit = MakeBtn("Edit", false); edit.Click += EditProduct;
        Button restock = MakeBtn("Receive Stock", false); restock.Click += RestockSelected;

        layout.Controls.Add(_search, 0, 0);
        layout.Controls.Add(_category, 1, 0);
        layout.Controls.Add(_stockFilter, 2, 0);
        layout.Controls.Add(add, 3, 0);
        layout.Controls.Add(edit, 4, 0);
        layout.Controls.Add(restock, 5, 0);
        toolbar.Controls.Add(layout);
        return toolbar;
    }

    private static Button MakeBtn(string text, bool primary)
    {
        Button b = Theme.ActionButton(text, primary ? "add" : "product", primary);
        b.Dock = DockStyle.Fill;
        b.AutoSize = false;
        b.MinimumSize = new Size(0, 0);
        b.Margin = new Padding(0, 2, 8, 2);
        return b;
    }

    private Control BuildGrid()
    {
        Panel host = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 0, 16, 0), Margin = Padding.Empty };
        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = Padding.Empty;
        _grid.RowTemplate.Height = 34;
        _grid.ColumnHeadersHeight = 36;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AllowUserToResizeRows = false;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Product", FillWeight = 24, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 160, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Sku", HeaderText = "SKU", Width = 95, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Barcode", HeaderText = "Barcode", Width = 110, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Category", HeaderText = "Category", Width = 120, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Price", HeaderText = "Price", Width = 95, ReadOnly = true, DefaultCellStyle = RightCell() });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Cost", HeaderText = "Cost", Width = 85, ReadOnly = true, DefaultCellStyle = RightCell() });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Margin", HeaderText = "Margin", Width = 75, ReadOnly = true, DefaultCellStyle = RightCell() });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Stock", HeaderText = "Stock", Width = 70, ReadOnly = true, DefaultCellStyle = RightCell() });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Status", Width = 100, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Actions", HeaderText = "Actions", Width = 120, ReadOnly = true });

        _grid.CellPainting += GridCellPainting;
        _grid.CellMouseClick += GridCellMouseClick;
        _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditProduct(s, EventArgs.Empty); };
        host.Controls.Add(_grid);
        return host;
    }

    private static DataGridViewCellStyle RightCell() => new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight };

    private Control BuildFooter()
    {
        Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 0, 16, 0), Margin = Padding.Empty };
        _summary.AutoSize = false;
        footer.Controls.Add(_summary);
        return footer;
    }

    private void LoadFilters()
    {
        _loading = true;
        _category.Items.Clear();
        _category.Items.Add(new Category { Id = 0, Name = "All categories" });
        foreach (Category c in Database.GetCategories()) _category.Items.Add(c);
        _category.DisplayMember = "Name";
        _category.SelectedIndex = 0;

        _stockFilter.Items.Clear();
        _stockFilter.Items.AddRange(new object[] { "All stock", "In stock", "Low stock", "Out of stock" });
        _stockFilter.SelectedIndex = 0;
        _loading = false;
    }

    private void LoadProducts()
    {
        int categoryId = (_category.SelectedItem as Category)?.Id ?? 0;
        string search = _search.Text.Trim();
        List<Product> products = Database.GetProducts(search, categoryId);

        string stockFilter = _stockFilter.SelectedItem?.ToString() ?? "All stock";
        if (stockFilter == "In stock") products = products.Where(p => p.StockLevel > 0 && p.StockLevel >= 5).ToList();
        else if (stockFilter == "Low stock") products = products.Where(p => p.StockLevel > 0 && p.StockLevel < 5).ToList();
        else if (stockFilter == "Out of stock") products = products.Where(p => p.StockLevel <= 0).ToList();

        _grid.Rows.Clear();
        foreach (Product p in products)
        {
            decimal margin = p.Price > 0 ? Math.Round((p.Price - p.Cost) / p.Price * 100m, 1) : 0m;
            int row = _grid.Rows.Add(p.Name, p.Sku, p.Barcode, p.CategoryName, Theme.Money(p.Price), Theme.Money(p.Cost), margin.ToString("0.#") + "%", p.StockLevel.ToString(), StatusText(p), "Edit  Del");
            _grid.Rows[row].Tag = p;
            if (p.StockLevel == 0) _grid.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
            else if (p.StockLevel < 5) _grid.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237);
        }

        int total = products.Count;
        int active = products.Count(p => p.IsActive);
        int low = products.Count(p => p.StockLevel > 0 && p.StockLevel < 5);
        int outOf = products.Count(p => p.StockLevel <= 0);
        decimal value = products.Sum(p => p.Cost * p.StockLevel);
        _totalLbl.Text = total.ToString();
        _activeLbl.Text = active.ToString();
        _lowLbl.Text = low.ToString();
        _outLbl.Text = outOf.ToString();
        _valueLbl.Text = Theme.Money(value);
        _summary.Text = $"{total} product(s) shown | Value {Theme.Money(value)} | Green = In Stock, Orange = Low Stock, Red = Out of Stock";
    }

    private static string StatusText(Product p)
    {
        if (p.StockLevel == 0) return "Out of Stock";
        if (p.StockLevel < 5) return "Low Stock";
        return "In Stock";
    }

    private void GridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        string header = _grid.Columns[e.ColumnIndex].Name;
        if (header != "Status" && header != "Actions") return;
        e.PaintBackground(e.CellBounds, true);
        e.Handled = true;

        if (header == "Status")
        {
            Product p = _grid.Rows[e.RowIndex].Tag as Product;
            if (p == null) return;
            Color fill = p.StockLevel == 0 ? Theme.Danger : p.StockLevel < 5 ? Theme.Warning : Theme.Success;
            Rectangle pill = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 7, e.CellBounds.Width - 16, 20);
            using GraphicsPath path = RoundedPath(pill, 10);
            using SolidBrush brush = new SolidBrush(fill);
            e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(e.Graphics, StatusText(p), Theme.TinyFont, pill, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        Rectangle left = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + 6, 46, 22);
        Rectangle right = new Rectangle(e.CellBounds.X + 58, e.CellBounds.Y + 6, 46, 22);
        using (SolidBrush b = new SolidBrush(Theme.PrimarySoft)) e.Graphics.FillRectangle(b, left);
        using (SolidBrush b = new SolidBrush(Color.FromArgb(254, 232, 230))) e.Graphics.FillRectangle(b, right);
        TextRenderer.DrawText(e.Graphics, "Edit", Theme.TinyFont, left, Theme.Maroon, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(e.Graphics, "Del", Theme.TinyFont, right, Theme.Danger, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void GridCellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        if (_grid.Columns[e.ColumnIndex].Name != "Actions") return;
        Product p = _grid.Rows[e.RowIndex].Tag as Product;
        if (p == null) return;
        _grid.Rows[e.RowIndex].Selected = true;
        if (e.X < 54) EditProduct(sender, EventArgs.Empty);
        else DeleteProduct(sender, EventArgs.Empty);
    }

    private Product SelectedProduct()
    {
        if (_grid.SelectedRows.Count > 0) return _grid.SelectedRows[0].Tag as Product;
        if (_grid.CurrentRow != null) return _grid.CurrentRow.Tag as Product;
        return null;
    }

    private void AddProduct(object sender, EventArgs e)
    {
        using ProductEditForm dialog = new ProductEditForm();
        if (dialog.ShowDialog(this) == DialogResult.OK) { LoadFilters(); LoadProducts(); }
    }

    private void EditProduct(object sender, EventArgs e)
    {
        Product p = SelectedProduct();
        if (p == null) { MessageBox.Show("Select a product first.", "Edit Product", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using ProductEditForm dialog = new ProductEditForm(p);
        if (dialog.ShowDialog(this) == DialogResult.OK) { LoadFilters(); LoadProducts(); }
    }

    private void RestockSelected(object sender, EventArgs e)
    {
        Product p = SelectedProduct();
        if (p == null) { MessageBox.Show("Select a product first.", "Receive Stock", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        MainForm.Current.OpenChild(new RestockForm(p.Id));
    }

    private void DeleteProduct(object sender, EventArgs e)
    {
        Product p = SelectedProduct();
        if (p == null) { MessageBox.Show("Select a product first.", "Delete Product", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (MessageBox.Show($"Delete '{p.Name}'? This cannot be undone.", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try
        {
            Database.Execute("DELETE FROM Products WHERE Id=@id", c => c.Parameters.AddWithValue("@id", p.Id));
            AuditService.Log("Product", p.Id.ToString(), "Delete", AppSession.CashierName, "Deleted from products view");
            LoadFilters(); LoadProducts();
        }
        catch (Exception ex)
        {
            MessageBox.Show("This product cannot be deleted because it is referenced by past transactions.\n\n" + ex.Message, "Referential Integrity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static GraphicsPath RoundedPath(Rectangle rectangle, int radius)
    {
        int diameter = radius * 2;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}