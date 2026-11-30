using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public sealed class RestockForm : Form
{
    private readonly ComboBox _products = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 330 };
    private readonly NumericUpDown _quantity = new NumericUpDown { Minimum = 1, Maximum = 10000, Value = 10, Font = Theme.UiFont, Width = 120 };
    private readonly TextBox _supplier = new TextBox { Font = Theme.UiFont, Width = 250 };
    private readonly TextBox _note = new TextBox { Font = Theme.UiFont, Width = 250 };
    private readonly ListView _movements = Theme.CreateListView();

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
        Panel entry = new Panel { Dock = DockStyle.Top, Height = 190, BackColor = Color.White, Padding = new Padding(20, 16, 0, 0) };
        Label title = Theme.Heading("Stock Receipt");
        title.Location = new Point(20, 14);
        entry.Controls.Add(title);

        AddField(entry, "Product", _products, 20, 60);
        AddField(entry, "Quantity", _quantity, 20, 106);
        AddField(entry, "Supplier", _supplier, 400, 60);
        AddField(entry, "Note", _note, 400, 106);

        Button post = Theme.ActionButton("Post Stock Receipt", "add", true);
        post.Location = new Point(20, 148);
        post.Click += PostReceipt;
        entry.Controls.Add(post);
        Controls.Add(entry);

        Label history = Theme.Heading("Recent Stock Movements");
        history.Location = new Point(20, 206);
        Controls.Add(history);

        _movements.Location = new Point(20, 248);
        _movements.Size = new Size(900, 300);
        _movements.Columns.Add("Date", 155);
        _movements.Columns.Add("Product", 230);
        _movements.Columns.Add("Change", 80, HorizontalAlignment.Right);
        _movements.Columns.Add("Reason", 110);
        _movements.Columns.Add("Reference", 180);
        Controls.Add(_movements);
    }

    private static void AddField(Panel panel, string caption, Control control, int x, int y)
    {
        Label label = new Label { Text = caption, Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(x, y + 5), AutoSize = true };
        control.Location = new Point(x + 90, y);
        panel.Controls.AddRange(new Control[] { label, control });
    }

    private void LoadProducts(int selectedId)
    {
        _products.Items.Clear();
        foreach (Product product in Database.GetProducts()) _products.Items.Add(product);
        if (_products.Items.Count == 0) return;

        int index = selectedId > 0
            ? _products.Items.Cast<object>().ToList().FindIndex(p => ((Product)p).Id == selectedId)
            : 0;
        _products.SelectedIndex = index < 0 ? 0 : index;
    }

    private void LoadMovements()
    {
        _movements.Items.Clear();
        var table = Database.Query(@"SELECT m.CreatedAt, p.Name AS Product, m.Change, m.Reason, m.Reference
                                     FROM StockMovements m JOIN Products p ON p.Id = m.ProductId
                                     ORDER BY m.Id DESC LIMIT 40");
        foreach (DataRow row in table.Rows)
        {
            int change = Convert.ToInt32(row["Change"]);
            ListViewItem item = new ListViewItem(row["CreatedAt"].ToString(), change > 0 ? "restock" : "sale");
            item.SubItems.Add(row["Product"].ToString());
            item.SubItems.Add((change > 0 ? "+" : "") + change);
            item.SubItems.Add(row["Reason"].ToString());
            item.SubItems.Add(row["Reference"].ToString());
            item.ForeColor = change > 0 ? Theme.Success : Theme.Text;
            _movements.Items.Add(item);
        }
    }

    private void PostReceipt(object sender, EventArgs e)
    {
        if (_products.SelectedItem == null)
        {
            MessageBox.Show("Choose a product.", "Receive Stock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Product product = (Product)_products.SelectedItem;
        int quantity = Convert.ToInt32(_quantity.Value);
        string reference = string.IsNullOrWhiteSpace(_supplier.Text) ? "Supplier not stated" : _supplier.Text.Trim();
        if (!string.IsNullOrWhiteSpace(_note.Text)) reference += " - " + _note.Text.Trim();

        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        try
        {
            using (SqliteCommand update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = "UPDATE Products SET StockLevel = StockLevel + @qty WHERE Id = @id";
                update.Parameters.AddWithValue("@qty", quantity);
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
            MessageBox.Show($"{quantity} unit(s) of {product.Name} were added to stock.",
                "Stock Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadMovements();
        }
        catch (Exception exception)
        {
            transaction.Rollback();
            MessageBox.Show("Stock receipt was rolled back.\n\n" + exception.Message,
                "Transaction Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
