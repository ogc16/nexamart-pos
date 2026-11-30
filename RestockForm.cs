using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public sealed class RestockForm : Form
{
    private readonly ComboBox _products = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 230 };
    private readonly ComboBox _adjustProducts = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 230 };
    private readonly TextBox _supplier = Theme.SearchBox("Supplier name (optional)");
    private readonly NumericUpDown _quantity = new NumericUpDown { Minimum = 1, Maximum = 10000, Value = 1, Font = Theme.UiFont, Width = 80 };
    private readonly NumericUpDown _cost = new NumericUpDown { Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Font = Theme.UiFont, Width = 110 };
    private readonly TextBox _note = Theme.SearchBox("Note (optional)");
    private readonly NumericUpDown _adjustQuantity = new NumericUpDown { Minimum = -10000, Maximum = 10000, Value = -1, Font = Theme.UiFont, Width = 90 };
    private readonly ComboBox _reason = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = Theme.UiFont,
        Width = 170,
        Items = { "Damaged", "Expired", "Theft", "Count Correction", "Found" }
    };
    private readonly TextBox _adjustNote = Theme.SearchBox("Note (optional)");
    private readonly DataGridView _movements = new DataGridView();
    private readonly Label _footer = Theme.Caption("Received Today +0 | Sold Today -0");
    private List<Product> _productList = new List<Product>();

    public RestockForm() : this(0)
    {
    }

    public RestockForm(int productId)
    {
        Text = "Receive Stock";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        LoadProducts(productId);
        LoadMovements();
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        TabControl tabs = new TabControl { Dock = DockStyle.Fill, Margin = Padding.Empty, Font = Theme.UiFont };
        TabPage receive = new TabPage("Receive Stock") { BackColor = Theme.Paper, Padding = new Padding(10, 8, 10, 8) };
        TabPage adjust = new TabPage("Adjust Stock") { BackColor = Theme.Paper, Padding = new Padding(10, 8, 10, 8) };
        receive.Controls.Add(BuildReceiptRow());
        adjust.Controls.Add(BuildAdjustRow());
        tabs.TabPages.Add(receive);
        tabs.TabPages.Add(adjust);
        root.Controls.Add(tabs, 0, 0);

        root.Controls.Add(new Label
        {
            Text = "Recent Stock Movements",
            Font = Theme.SectionFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(16, 0, 16, 0)
        }, 0, 1);

        Theme.StyleGrid(_movements);
        _movements.Dock = DockStyle.Fill;
        _movements.Margin = new Padding(16, 6, 16, 6);
        _movements.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _movements.RowTemplate.Height = 32;
        _movements.ColumnHeadersHeight = 34;
        _movements.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Date", Width = 180, ReadOnly = true });
        _movements.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Product",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 100,
            MinimumWidth = 160,
            ReadOnly = true
        });
        _movements.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Change",
            Width = 84,
            ReadOnly = true,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _movements.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Reason", Width = 130, ReadOnly = true });
        _movements.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Reference", Width = 170, ReadOnly = true });
        _movements.CellFormatting += MovementsCellFormatting;
        root.Controls.Add(_movements, 0, 2);

        Panel footer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = new Padding(16, 0, 16, 0)
        };
        _footer.Dock = DockStyle.Fill;
        _footer.AutoSize = false;
        _footer.TextAlign = ContentAlignment.MiddleLeft;
        _footer.Margin = Padding.Empty;
        footer.Controls.Add(_footer);
        root.Controls.Add(footer, 0, 3);

        Controls.Add(root);
    }

    private FlowLayoutPanel BuildReceiptRow()
    {
        FlowLayoutPanel row = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        row.Controls.Add(Field("Product", _products));
        row.Controls.Add(Field("Supplier", _supplier, 150));
        row.Controls.Add(Field("Quantity", _quantity, 80));
        row.Controls.Add(Field("Cost Price (KSh)", _cost, 110));
        row.Controls.Add(Field("Note", _note, 160));

        Button post = Theme.ActionButton("Post Stock Receipt", "add", true);
        post.AutoSize = false;
        post.Size = new Size(160, 36);
        post.Margin = new Padding(4, 20, 0, 0);
        post.Click += PostReceipt;
        row.Controls.Add(Field(" ", post, 160, 20));
        return row;
    }

    private FlowLayoutPanel BuildAdjustRow()
    {
        FlowLayoutPanel row = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        row.Controls.Add(Field("Product", _adjustProducts));
        row.Controls.Add(Field("Reason", _reason, 170));
        row.Controls.Add(Field("Quantity (+/-)", _adjustQuantity, 90));
        row.Controls.Add(Field("Note", _adjustNote, 200));

        Button post = Theme.ActionButton("Post Adjustment", "edit", true);
        post.AutoSize = false;
        post.Size = new Size(150, 36);
        post.Margin = new Padding(4, 20, 0, 0);
        post.Click += PostAdjustment;
        row.Controls.Add(Field(" ", post, 150, 20));
        return row;
    }

    private static Panel Field(string caption, Control control, int width = 230, int topMargin = 0)
    {
        Panel panel = new Panel
        {
            Size = new Size(width + 8, 72),
            Margin = new Padding(0, 0, 8, 0),
            BackColor = Theme.Paper
        };
        Label label = new Label
        {
            Text = caption,
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            Location = new Point(0, 6),
            AutoSize = true
        };
        control.Width = width;
        control.Location = new Point(0, 24 + topMargin);
        panel.Controls.Add(label);
        panel.Controls.Add(control);
        return panel;
    }

    private void LoadProducts(int selectedId)
    {
        _productList = Database.GetProducts();
        _products.DataSource = _productList.ToList();
        _products.DisplayMember = "Name";
        _products.ValueMember = "Id";
        _adjustProducts.DataSource = _productList.ToList();
        _adjustProducts.DisplayMember = "Name";
        _adjustProducts.ValueMember = "Id";
        if (_productList.Count == 0) return;

        Product selected = selectedId > 0 ? _productList.FirstOrDefault(p => p.Id == selectedId) : null;
        int index = selected == null ? 0 : _productList.IndexOf(selected);
        _products.SelectedIndex = index;
        _adjustProducts.SelectedIndex = index;
    }

    private Product SelectedProduct(ComboBox combo)
    {
        if (combo.SelectedValue == null) return null;
        int id = Convert.ToInt32(combo.SelectedValue);
        return _productList.FirstOrDefault(p => p.Id == id);
    }

    private void LoadMovements()
    {
        _movements.Rows.Clear();
        DataTable table = Database.Query(@"SELECT m.CreatedAt, p.Name AS Product, m.Change, m.Reason, m.Reference
                                           FROM StockMovements m JOIN Products p ON p.Id = m.ProductId
                                           ORDER BY m.Id DESC LIMIT 100");
        foreach (DataRow row in table.Rows)
        {
            int change = Convert.ToInt32(row["Change"]);
            _movements.Rows.Add(
                FormatDate(row["CreatedAt"]),
                row["Product"].ToString(),
                (change > 0 ? "+" : string.Empty) + change,
                row["Reason"].ToString(),
                ShortReference(row["Reference"].ToString()));
        }

        decimal received = Convert.ToDecimal(Database.Scalar(
            @"SELECT IFNULL(SUM(Change),0) FROM StockMovements
              WHERE date(CreatedAt) = date('now','localtime') AND Change > 0"));
        decimal sold = Convert.ToDecimal(Database.Scalar(
            @"SELECT IFNULL(SUM(Change),0) FROM StockMovements
              WHERE date(CreatedAt) = date('now','localtime') AND lower(Reason) = 'sale'"));
        _footer.Text = $"Received Today +{received:0} | Sold Today {sold:0}";
    }

    private static string FormatDate(object value)
    {
        if (value == null || value == DBNull.Value) return string.Empty;
        if (DateTime.TryParse(value.ToString(), out DateTime date))
            return date.ToString("dd MMM yyyy, HH:mm");
        return value.ToString();
    }

    private static string ShortReference(string reference)
    {
        string value = (reference ?? string.Empty).Trim();
        if (value.Length == 0) return "—";
        if (!value.StartsWith("INV-", StringComparison.OrdinalIgnoreCase)) return value;
        string[] parts = value.Split('-');
        return "#" + (parts.LastOrDefault() ?? value);
    }

    private void MovementsCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        if (_movements.Columns[e.ColumnIndex].HeaderText != "Change") return;
        string reason = _movements.Rows[e.RowIndex].Cells[3].Value?.ToString() ?? string.Empty;
        bool adjustment = new[] { "Damaged", "Expired", "Theft", "Count Correction", "Found" }
            .Any(item => string.Equals(item, reason, StringComparison.OrdinalIgnoreCase));
        string text = e.Value?.ToString() ?? string.Empty;
        bool positive = text.StartsWith("+");
        e.CellStyle.ForeColor = adjustment ? Theme.Danger : positive ? Theme.Success : Theme.Muted;
        e.CellStyle.Font = Theme.SectionFont;
    }

    private void PostReceipt(object sender, EventArgs e)
    {
        Product product = SelectedProduct(_products);
        if (product == null)
        {
            MessageBox.Show("Choose a product.", "Receive Stock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int quantity = Convert.ToInt32(_quantity.Value);
        decimal cost = _cost.Value;
        int before = product.StockLevel;
        int after = before + quantity;
        string supplier = string.IsNullOrWhiteSpace(_supplier.Text) ? "—" : _supplier.Text.Trim();
        string note = string.IsNullOrWhiteSpace(_note.Text) ? string.Empty : " - " + _note.Text.Trim();
        string reference = supplier + note;

        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        try
        {
            using (SqliteCommand update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = "UPDATE Products SET StockLevel = StockLevel + @qty, Cost = @cost WHERE Id = @id";
                update.Parameters.AddWithValue("@qty", quantity);
                update.Parameters.AddWithValue("@cost", cost);
                update.Parameters.AddWithValue("@id", product.Id);
                if (update.ExecuteNonQuery() == 0) throw new InvalidOperationException("Product no longer exists.");
            }

            using (SqliteCommand movement = connection.CreateCommand())
            {
                movement.Transaction = transaction;
                movement.CommandText = @"INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt)
                                         VALUES(@id, @change, 'Restock', @reference, @date)";
                movement.Parameters.AddWithValue("@id", product.Id);
                movement.Parameters.AddWithValue("@change", quantity);
                movement.Parameters.AddWithValue("@reference", reference);
                movement.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                movement.ExecuteNonQuery();
            }

            transaction.Commit();
            LoadProducts(product.Id);
            LoadMovements();
            MessageBox.Show($"Stock updated: {product.Name} {before} -> {after} (+{quantity})",
                "Stock Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            ClearReceipt();
        }
        catch (Exception exception)
        {
            transaction.Rollback();
            MessageBox.Show("Stock receipt was rolled back.\n\n" + exception.Message,
                "Transaction Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void PostAdjustment(object sender, EventArgs e)
    {
        Product product = SelectedProduct(_adjustProducts);
        if (product == null)
        {
            MessageBox.Show("Choose a product.", "Adjust Stock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_reason.SelectedItem == null)
        {
            MessageBox.Show("Choose a reason for the adjustment.", "Adjust Stock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int change = Convert.ToInt32(_adjustQuantity.Value);
        if (change == 0)
        {
            MessageBox.Show("Quantity cannot be zero.", "Adjust Stock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string reason = _reason.SelectedItem.ToString();
        int before = product.StockLevel;
        int after = before + change;
        if (after < 0)
        {
            MessageBox.Show("Adjustment would make stock negative.", "Adjust Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string reference = string.IsNullOrWhiteSpace(_adjustNote.Text) ? "—" : _adjustNote.Text.Trim();
        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        try
        {
            using (SqliteCommand update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = "UPDATE Products SET StockLevel = StockLevel + @change WHERE Id = @id AND StockLevel + @change >= 0";
                update.Parameters.AddWithValue("@change", change);
                update.Parameters.AddWithValue("@id", product.Id);
                if (update.ExecuteNonQuery() == 0) throw new InvalidOperationException("Stock changed while posting the adjustment.");
            }

            using (SqliteCommand movement = connection.CreateCommand())
            {
                movement.Transaction = transaction;
                movement.CommandText = @"INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt)
                                         VALUES(@id, @change, @reason, @reference, @date)";
                movement.Parameters.AddWithValue("@id", product.Id);
                movement.Parameters.AddWithValue("@change", change);
                movement.Parameters.AddWithValue("@reason", reason);
                movement.Parameters.AddWithValue("@reference", reference);
                movement.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                movement.ExecuteNonQuery();
            }

            transaction.Commit();
            LoadProducts(product.Id);
            LoadMovements();
            MessageBox.Show($"Stock updated: {product.Name} {before} -> {after} ({change:+0;-0;0})",
                "Adjustment Posted", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _adjustNote.Clear();
            _reason.SelectedIndex = 0;
            _adjustQuantity.Value = -1;
        }
        catch (Exception exception)
        {
            transaction.Rollback();
            MessageBox.Show("Adjustment was rolled back.\n\n" + exception.Message,
                "Transaction Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearReceipt()
    {
        _supplier.Clear();
        _note.Clear();
        _quantity.Value = 1;
        _cost.Value = 0;
    }
}
