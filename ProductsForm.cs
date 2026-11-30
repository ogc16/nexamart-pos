using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class ProductsForm : Form
{
    private readonly TextBox _search = new TextBox { Font = Theme.UiFont, Dock = DockStyle.Fill, Padding = new Padding(4) };
    private readonly TreeView _categories = Theme.CreateTree();
    private readonly ListView _list = Theme.CreateListView();
    private readonly Label _count = Theme.Caption("0 products");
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
        SplitContainer split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 250,
            BackColor = Theme.Border
        };
        split.Panel1.BackColor = Color.White;
        split.Panel2.BackColor = Theme.Background;

        Panel leftHeader = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(14, 14, 0, 0) };
        leftHeader.Controls.Add(new Label
        {
            Text = "CATEGORIES",
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Theme.Muted,
            AutoSize = true
        });
        _categories.Dock = DockStyle.Fill;
        _categories.BorderStyle = BorderStyle.None;
        _categories.AfterSelect += (s, e) =>
        {
            _categoryId = e.Node.Name.StartsWith("cat") ? Convert.ToInt32(e.Node.Name.Substring(3)) : 0;
            LoadProducts();
        };
        split.Panel1.Controls.Add(leftHeader);
        split.Panel1.Controls.Add(_categories);

        ToolStrip actions = new ToolStrip
        {
            Dock = DockStyle.Top,
            BackColor = Color.White,
            GripStyle = ToolStripGripStyle.Hidden,
            Padding = new Padding(12, 6, 0, 6),
            ImageScalingSize = new Size(20, 20)
        };
        actions.Items.Add(Button("Add Product", "add", AddProduct));
        actions.Items.Add(Button("Edit", "edit", EditProduct));
        actions.Items.Add(Button("Restock", "restock", RestockSelected));
        actions.Items.Add(Button("Delete", "delete", DeleteProduct));
        split.Panel2.Controls.Add(actions);

        Panel searchPanel = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, Padding = new Padding(14, 11, 14, 11) };
        Label searchLabel = new Label { Text = "Search", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(14, 18), AutoSize = true };
        _search.Location = new Point(68, 12);
        _search.Size = new Size(400, 30);
        _search.TextChanged += (s, e) => LoadProducts();
        searchPanel.Controls.AddRange(new Control[] { searchLabel, _search });
        split.Panel2.Controls.Add(searchPanel);

        _list.Dock = DockStyle.Fill;
        _list.BackColor = Color.White;
        _list.Columns.Add("Product", 230);
        _list.Columns.Add("SKU", 120);
        _list.Columns.Add("Category", 140);
        _list.Columns.Add("Price", 110, HorizontalAlignment.Right);
        _list.Columns.Add("Stock", 80, HorizontalAlignment.Right);
        _list.Columns.Add("Status", 110);
        _list.DoubleClick += (s, e) => EditProduct(s, e);
        ContextMenuStrip context = new ContextMenuStrip();
        context.Items.Add("Edit product", Theme.Icon("edit", 16), EditProduct);
        context.Items.Add("Receive stock", Theme.Icon("restock", 16), RestockSelected);
        _list.ContextMenuStrip = context;
        split.Panel2.Controls.Add(_list);

        Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 32, BackColor = Color.White, Padding = new Padding(16, 7, 0, 0) };
        _count.Location = new Point(16, 7);
        footer.Controls.Add(_count);
        split.Panel2.Controls.Add(footer);

        Controls.Add(split);
    }

    private static ToolStripButton Button(string text, string iconKey, EventHandler handler)
    {
        ToolStripButton button = new ToolStripButton(text, Theme.Icon(iconKey, 20))
        {
            DisplayStyle = ToolStripItemDisplayStyle.ImageAndText,
            Font = Theme.SmallFont,
            ForeColor = Theme.Text,
            Padding = new Padding(6, 2, 6, 2),
            AutoSize = true
        };
        button.Click += handler;
        return button;
    }

    private void LoadCategories()
    {
        _categories.Nodes.Clear();
        _categories.Nodes.Add("all", "All Products", "dashboard", "dashboard");
        DataTable table = Database.Query("SELECT Id, Name FROM Categories ORDER BY Name");
        foreach (DataRow row in table.Rows)
        {
            int id = Convert.ToInt32(row["Id"]);
            string icon = id switch
            {
                1 => "drink", 2 => "snack", 3 => "grocery", 4 => "care",
                5 => "home", 6 => "stationery", 7 => "tech", _ => "fresh"
            };
            _categories.Nodes.Add("cat" + id, row["Name"].ToString(), icon, icon);
        }
        _categories.SelectedNode = _categories.Nodes[0];
    }

    private void LoadProducts()
    {
        _list.Items.Clear();
        System.Collections.Generic.List<Product> products = Database.GetProducts(_search.Text.Trim(), _categoryId);
        foreach (Product product in products)
        {
            ListViewItem item = new ListViewItem(product.Name, product.ImageKey)
            {
                Tag = product,
                BackColor = product.IsLowStock ? Color.FromArgb(255, 246, 236) : Color.White
            };
            item.SubItems.Add(product.Sku);
            item.SubItems.Add(product.CategoryName);
            item.SubItems.Add(Theme.Money(product.Price));
            item.SubItems.Add(product.StockLevel.ToString());
            item.SubItems.Add(product.IsLowStock ? "LOW STOCK" : "In stock");
            item.ForeColor = product.IsLowStock ? Theme.Warning : Theme.Text;
            _list.Items.Add(item);
        }
        _count.Text = products.Count + " product(s)   |   Orange rows need replenishment";
    }

    private Product SelectedProduct()
    {
        return _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Tag as Product : null;
    }

    private void AddProduct(object sender, EventArgs e)
    {
        ProductEditForm dialog = new ProductEditForm();
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadProducts();
    }

    private void EditProduct(object sender, EventArgs e)
    {
        Product product = SelectedProduct();
        if (product == null)
        {
            MessageBox.Show("Select a product first.", "Edit Product", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ProductEditForm dialog = new ProductEditForm(product);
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
        ((MainForm)MdiParent).OpenChild(new RestockForm(product.Id));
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
            LoadProducts();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                "This product cannot be deleted because it is referenced by past transactions.\n\n" + exception.Message,
                "Referential Integrity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
