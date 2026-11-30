using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class ProductsForm : Form
{
    private readonly TextBox _search = Theme.SearchBox("Search by product name or SKU...");
    private readonly ComboBox _categoryCombo = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Theme.UiFont,
        FlatStyle = FlatStyle.Flat,
        Width = 170
    };
    private readonly FlowLayoutPanel _categoryList = new FlowLayoutPanel
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
        BackColor = Theme.Paper,
        Margin = Padding.Empty,
        Padding = new Padding(10, 4, 10, 10)
    };
    private readonly DataGridView _grid = new DataGridView();
    private readonly Label _count = Theme.Caption("0 product(s)");
    private bool _loadingCategories;
    private int _categoryId;

    public ProductsForm()
    {
        Text = "Products & Inventory";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        LoadCategories();
        LoadProducts();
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
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        Panel categories = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Margin = Padding.Empty
        };
        Panel categoryHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = Theme.Paper,
            Padding = new Padding(14, 12, 10, 0)
        };
        categoryHeader.Controls.Add(new Label
        {
            Text = "CATEGORIES",
            Font = Theme.SectionFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        });
        categories.Controls.Add(_categoryList);
        categories.Controls.Add(categoryHeader);
        root.Controls.Add(categories, 0, 0);

        TableLayoutPanel workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        workspace.Controls.Add(BuildToolbar(), 0, 0);

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = Padding.Empty;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _grid.RowTemplate.Height = 34;
        _grid.ColumnHeadersHeight = 36;
        _grid.AllowUserToResizeRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Product Name",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 100,
            MinimumWidth = 180,
            ReadOnly = true
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SKU", Width = 110, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Category", Width = 130, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Selling Price",
            Width = 130,
            ReadOnly = true,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Stock Qty",
            Width = 100,
            ReadOnly = true,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", Width = 118, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Actions", Width = 130, ReadOnly = true });
        _grid.CellPainting += GridCellPainting;
        _grid.CellMouseClick += GridCellMouseClick;
        _grid.DoubleClick += (s, e) => EditProduct(s, e);
        workspace.Controls.Add(_grid, 0, 1);

        Panel footer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = new Padding(16, 0, 16, 0)
        };
        _count.Dock = DockStyle.Fill;
        _count.AutoSize = false;
        _count.TextAlign = ContentAlignment.MiddleLeft;
        _count.Margin = Padding.Empty;
        footer.Controls.Add(_count);
        workspace.Controls.Add(footer, 0, 2);

        root.Controls.Add(workspace, 1, 0);
        Controls.Add(root);
    }

    private Panel BuildToolbar()
    {
        Panel toolbar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = new Padding(16, 12, 16, 10)
        };
        toolbar.Paint += (sender, e) =>
        {
            using Pen pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, toolbar.Height - 1, toolbar.Width, toolbar.Height - 1);
        };

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));

        layout.Controls.Add(new Label
        {
            Text = "Search",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        }, 0, 0);

        _search.Dock = DockStyle.Fill;
        _search.Margin = new Padding(0, 6, 12, 6);
        _search.TextChanged += (s, e) => LoadProducts();
        layout.Controls.Add(_search, 1, 0);

        _categoryCombo.Dock = DockStyle.Fill;
        _categoryCombo.Margin = new Padding(0, 6, 12, 6);
        _categoryCombo.SelectedIndexChanged += (s, e) =>
        {
            if (_loadingCategories || _categoryCombo.SelectedValue == null) return;
            _categoryId = Convert.ToInt32(_categoryCombo.SelectedValue);
            MarkActiveCategory();
            LoadProducts();
        };
        layout.Controls.Add(_categoryCombo, 2, 0);

        Button add = Theme.ActionButton("+ Add Product", "add", true);
        add.Dock = DockStyle.Fill;
        add.AutoSize = false;
        add.Margin = new Padding(0, 5, 0, 5);
        add.Click += AddProduct;
        layout.Controls.Add(add, 3, 0);

        toolbar.Controls.Add(layout);
        return toolbar;
    }

    private void LoadCategories()
    {
        _loadingCategories = true;
        _categoryList.Controls.Clear();

        DataTable table = Database.Query(@"SELECT 0 AS Id, 'All Products (' || (SELECT COUNT(*) FROM Products) || ')' AS Name
                                           UNION ALL
                                           SELECT c.Id, c.Name || ' (' || COUNT(p.Id) || ')'
                                           FROM Categories c LEFT JOIN Products p ON p.CategoryId = c.Id
                                           GROUP BY c.Id ORDER BY Id");
        _categoryCombo.DataSource = table;
        _categoryCombo.DisplayMember = "Name";
        _categoryCombo.ValueMember = "Id";
        _categoryCombo.SelectedValue = _categoryId;

        foreach (DataRow row in table.Rows)
        {
            int id = Convert.ToInt32(row["Id"]);
            Button button = new Button
            {
                Text = "  " + row["Name"],
                Font = Theme.UiFont,
                FlatStyle = FlatStyle.Flat,
                BackColor = id == _categoryId ? Theme.Maroon : Theme.Paper,
                ForeColor = id == _categoryId ? Color.White : Theme.Ink,
                TextAlign = ContentAlignment.MiddleLeft,
                Size = new Size(176, 34),
                Margin = new Padding(0, 0, 0, 6),
                Cursor = Cursors.Hand,
                Tag = id
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = id == _categoryId ? Theme.MaroonDark : Theme.PrimarySoft;
            button.Click += (s, e) =>
            {
                _categoryId = id;
                _categoryCombo.SelectedValue = id;
                MarkActiveCategory();
                LoadProducts();
            };
            _categoryList.Controls.Add(button);
        }

        _loadingCategories = false;
    }

    private void MarkActiveCategory()
    {
        foreach (Control control in _categoryList.Controls)
        {
            if (control is not Button button || button.Tag is not int id) continue;
            bool active = id == _categoryId;
            button.BackColor = active ? Theme.Maroon : Theme.Paper;
            button.ForeColor = active ? Color.White : Theme.Ink;
            button.FlatAppearance.MouseOverBackColor = active ? Theme.MaroonDark : Theme.PrimarySoft;
        }
    }

    private void LoadProducts()
    {
        _grid.Rows.Clear();
        System.Collections.Generic.List<Product> products = Database.GetProducts(_search.Text.Trim(), _categoryId);
        foreach (Product product in products)
        {
            int row = _grid.Rows.Add(
                product.Name,
                product.Sku,
                product.CategoryName,
                Theme.Money(product.Price),
                product.StockLevel.ToString(),
                StatusText(product),
                "Edit   Delete");
            _grid.Rows[row].Tag = product;
            if (product.StockLevel == 0)
                _grid.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(0xFE, 0xF2, 0xF2);
            else if (product.StockLevel < 5)
                _grid.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(0xFF, 0xF7, 0xED);
        }
        _count.Text = products.Count + " product(s) | Green = In Stock, Orange = Low Stock, Red = Out of Stock";
    }

    private static string StatusText(Product product)
    {
        if (product.StockLevel == 0) return "Out of Stock";
        if (product.StockLevel < 5) return "Low Stock";
        return "In Stock";
    }

    private void GridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

        string header = _grid.Columns[e.ColumnIndex].HeaderText;
        if (header != "Status" && header != "Actions") return;

        e.PaintBackground(e.CellBounds, true);
        e.Handled = true;

        if (header == "Status")
        {
            Product product = _grid.Rows[e.RowIndex].Tag as Product;
            if (product == null) return;
            Color fill = product.StockLevel == 0 ? Theme.Danger : product.StockLevel < 5 ? Theme.Warning : Theme.Success;
            Rectangle pill = new Rectangle(e.CellBounds.X + 12, e.CellBounds.Y + 7, e.CellBounds.Width - 24, 20);
            using GraphicsPath path = RoundedPath(pill, 10);
            using SolidBrush brush = new SolidBrush(fill);
            e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(e.Graphics, StatusText(product), Theme.TinyFont, pill, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        Rectangle left = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + 6, 56, 22);
        Rectangle right = new Rectangle(e.CellBounds.X + 68, e.CellBounds.Y + 6, 56, 22);
        using (SolidBrush edit = new SolidBrush(Theme.PrimarySoft))
            e.Graphics.FillRectangle(edit, left);
        using (SolidBrush delete = new SolidBrush(Color.FromArgb(0xFE, 0xE8, 0xE6)))
            e.Graphics.FillRectangle(delete, right);
        TextRenderer.DrawText(e.Graphics, "Edit", Theme.TinyFont, left, Theme.Maroon,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(e.Graphics, "Delete", Theme.TinyFont, right, Theme.Danger,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void GridCellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        if (_grid.Columns[e.ColumnIndex].HeaderText != "Actions") return;
        Product product = _grid.Rows[e.RowIndex].Tag as Product;
        if (product == null) return;

        _grid.Rows[e.RowIndex].Selected = true;
        if (e.X < 64) EditProduct(sender, e);
        else DeleteProduct(sender, e);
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
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadCategories();
            LoadProducts();
        }
    }

    private void EditProduct(object sender, EventArgs e)
    {
        Product product = SelectedProduct();
        if (product == null)
        {
            MessageBox.Show("Select a product first.", "Edit Product", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using ProductEditForm dialog = new ProductEditForm(product);
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadProducts();
    }

    private void RestockSelected(object sender, EventArgs e)
    {
        Product product = SelectedProduct();
        if (product == null)
        {
            MessageBox.Show("Select a product first.", "Receive Stock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        MainForm.Current.OpenChild(new RestockForm(product.Id));
    }

    private void DeleteProduct(object sender, EventArgs e)
    {
        Product product = SelectedProduct();
        if (product == null)
        {
            MessageBox.Show("Select a product first.", "Delete Product", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        DialogResult answer = MessageBox.Show(
            $"Delete '{product.Name}'? This cannot be undone.",
            "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        try
        {
            Database.Execute("DELETE FROM Products WHERE Id = @id", command =>
                command.Parameters.AddWithValue("@id", product.Id));
            LoadCategories();
            LoadProducts();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                "This product cannot be deleted because it is referenced by past transactions.\n\n" + exception.Message,
                "Referential Integrity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
