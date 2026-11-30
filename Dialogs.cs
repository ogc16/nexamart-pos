using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class ProductEditForm : Form
{
    private readonly Product _product;
    private readonly TextBox _name = new TextBox { Font = Theme.UiFont, Width = 360 };
    private readonly TextBox _sku = new TextBox { Font = Theme.UiFont, Width = 200 };
    private readonly ComboBox _category = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 200 };
    private readonly NumericUpDown _price = NumericBox();
    private readonly NumericUpDown _cost = NumericBox();
    private readonly NumericUpDown _stock = NumericBox();
    private readonly NumericUpDown _reorder = NumericBox();
    private readonly ComboBox _icon = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 200 };

    public ProductEditForm(Product product = null)
    {
        _product = product;
        Text = product == null ? "Add Product" : "Edit Product - " + product.Name;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(540, 430);
        BackColor = Color.White;
        Font = Theme.UiFont;
        BuildInterface();
        LoadData();
    }

    private static NumericUpDown NumericBox()
    {
        return new NumericUpDown
        {
            Minimum = 0, Maximum = 1000000, DecimalPlaces = 2,
            Font = Theme.UiFont, Width = 160
        };
    }

    private void BuildInterface()
    {
        Panel content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 20, 24, 60) };
        int y = 18;
        AddRow(content, "Product name *", _name, ref y);
        AddRow(content, "SKU *", _sku, ref y);
        AddRow(content, "Category", _category, ref y);
        AddRow(content, "Selling price (KSh)", _price, ref y);
        AddRow(content, "Cost price (KSh)", _cost, ref y);
        AddRow(content, "Units in stock", _stock, ref y);
        AddRow(content, "Reorder level", _reorder, ref y);
        AddRow(content, "Icon", _icon, ref y);
        content.Controls.Add(new Label
        {
            Text = "* required   |   Stock changes are recorded when sales or receipts are posted",
            Font = Theme.SmallFont, ForeColor = Theme.Muted,
            Location = new Point(24, 346), AutoSize = true
        });

        Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252) };
        Button save = Theme.ActionButton("Save Product", "add", true);
        save.Location = new Point(24, 10);
        save.Click += Save;
        Button cancel = Theme.ActionButton("Cancel", "exit");
        cancel.Location = new Point(146, 10);
        cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        footer.Controls.AddRange(new Control[] { save, cancel });

        Controls.Add(content);
        Controls.Add(footer);
    }

    private static void AddRow(Panel panel, string caption, Control control, ref int y)
    {
        Label label = new Label { Text = caption, Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(24, y + 4), AutoSize = true };
        control.Location = new Point(210, y);
        panel.Controls.AddRange(new Control[] { label, control });
        y += 40;
    }

    private void LoadData()
    {
        DataTable categories = Database.Query("SELECT Id, Name FROM Categories ORDER BY Name");
        _category.DataSource = categories;
        _category.DisplayMember = "Name";
        _category.ValueMember = "Id";

        _icon.Items.AddRange(new object[] { "product", "drink", "snack", "grocery", "care", "home", "stationery", "tech", "fresh" });

        if (_product == null)
        {
            _price.Value = 100;
            _cost.Value = 60;
            _reorder.Value = 5;
            _icon.SelectedIndex = 0;
            if (_category.Items.Count > 0) _category.SelectedIndex = 0;
            return;
        }

        _name.Text = _product.Name;
        _sku.Text = _product.Sku;
        _category.SelectedValue = _product.CategoryId;
        _price.Value = _product.Price;
        _cost.Value = _product.Cost;
        _stock.Value = _product.StockLevel;
        _reorder.Value = _product.ReorderLevel;
        _icon.SelectedItem = _product.ImageKey;
        if (_icon.SelectedIndex < 0) _icon.SelectedIndex = 0;
    }

    private void Save(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_name.Text) || string.IsNullOrWhiteSpace(_sku.Text))
        {
            MessageBox.Show("Name and SKU are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            if (_product == null)
            {
                Database.Execute(@"INSERT INTO Products(Name, Sku, CategoryId, Price, Cost, StockLevel, ReorderLevel, ImageKey)
                                   VALUES(@n, @s, @c, @p, @co, @st, @r, @i)", command =>
                {
                    command.Parameters.AddWithValue("@n", _name.Text.Trim());
                    command.Parameters.AddWithValue("@s", _sku.Text.Trim().ToUpperInvariant());
                    command.Parameters.AddWithValue("@c", _category.SelectedValue);
                    command.Parameters.AddWithValue("@p", _price.Value);
                    command.Parameters.AddWithValue("@co", _cost.Value);
                    command.Parameters.AddWithValue("@st", Convert.ToInt32(_stock.Value));
                    command.Parameters.AddWithValue("@r", Convert.ToInt32(_reorder.Value));
                    command.Parameters.AddWithValue("@i", _icon.Text);
                });
            }
            else
            {
                Database.Execute(@"UPDATE Products SET Name=@n, Sku=@s, CategoryId=@c, Price=@p, Cost=@co,
                                   StockLevel=@st, ReorderLevel=@r, ImageKey=@i WHERE Id=@id", command =>
                {
                    command.Parameters.AddWithValue("@n", _name.Text.Trim());
                    command.Parameters.AddWithValue("@s", _sku.Text.Trim().ToUpperInvariant());
                    command.Parameters.AddWithValue("@c", _category.SelectedValue);
                    command.Parameters.AddWithValue("@p", _price.Value);
                    command.Parameters.AddWithValue("@co", _cost.Value);
                    command.Parameters.AddWithValue("@st", Convert.ToInt32(_stock.Value));
                    command.Parameters.AddWithValue("@r", Convert.ToInt32(_reorder.Value));
                    command.Parameters.AddWithValue("@i", _icon.Text);
                    command.Parameters.AddWithValue("@id", _product.Id);
                });
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show("Product could not be saved.\n\n" + exception.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

public sealed class CustomerEditForm : Form
{
    private readonly Customer _customer;
    private readonly TextBox _name = new TextBox { Font = Theme.UiFont, Width = 340 };
    private readonly TextBox _phone = new TextBox { Font = Theme.UiFont, Width = 240 };
    private readonly TextBox _email = new TextBox { Font = Theme.UiFont, Width = 340 };

    public CustomerEditForm(Customer customer = null)
    {
        _customer = customer;
        Text = customer == null ? "Add Customer" : "Edit Customer";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(500, 260);
        BackColor = Color.White;
        Font = Theme.UiFont;

        Panel content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 20, 24, 60) };
        int y = 22;
        AddRow(content, "Full name *", _name, ref y);
        AddRow(content, "Phone", _phone, ref y);
        AddRow(content, "Email", _email, ref y);

        Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252) };
        Button save = Theme.ActionButton("Save Customer", "add", true);
        save.Location = new Point(24, 10);
        save.Click += Save;
        Button cancel = Theme.ActionButton("Cancel", "exit");
        cancel.Location = new Point(146, 10);
        cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        footer.Controls.AddRange(new Control[] { save, cancel });

        Controls.Add(content);
        Controls.Add(footer);

        if (customer != null)
        {
            _name.Text = customer.Name;
            _phone.Text = customer.Phone;
            _email.Text = customer.Email;
        }
    }

    private static void AddRow(Panel panel, string caption, Control control, ref int y)
    {
        Label label = new Label { Text = caption, Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(24, y + 4), AutoSize = true };
        control.Location = new Point(150, y);
        panel.Controls.AddRange(new Control[] { label, control });
        y += 46;
    }

    private void Save(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show("Customer name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_customer == null)
        {
            Database.Execute(@"INSERT INTO Customers(Name, Phone, Email, CreatedAt) VALUES(@n, @p, @e, @d)", command =>
            {
                command.Parameters.AddWithValue("@n", _name.Text.Trim());
                command.Parameters.AddWithValue("@p", _phone.Text.Trim());
                command.Parameters.AddWithValue("@e", _email.Text.Trim());
                command.Parameters.AddWithValue("@d", DateTime.Today.ToString("yyyy-MM-dd"));
            });
        }
        else
        {
            Database.Execute("UPDATE Customers SET Name=@n, Phone=@p, Email=@e WHERE Id=@id", command =>
            {
                command.Parameters.AddWithValue("@n", _name.Text.Trim());
                command.Parameters.AddWithValue("@p", _phone.Text.Trim());
                command.Parameters.AddWithValue("@e", _email.Text.Trim());
                command.Parameters.AddWithValue("@id", _customer.Id);
            });
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}

public sealed class ReceiptForm : Form
{
    public ReceiptForm(string invoice)
    {
        Text = "Receipt - " + invoice;
        ClientSize = new Size(520, 620);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        BackColor = Color.White;

        TextBox receipt = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Dock = DockStyle.Fill,
            Font = Theme.MonoFont,
            BackColor = Color.FromArgb(250, 251, 253),
            Text = BuildReceipt(invoice)
        };
        Controls.Add(receipt);
    }

    private static string BuildReceipt(string invoice)
    {
        DataTable sale = Database.Query(@"SELECT s.*, c.Name AS Customer, c.Phone AS Phone
                                          FROM Sales s JOIN Customers c ON c.Id = s.CustomerId
                                          WHERE s.InvoiceNo = @invoice",
            command => command.Parameters.AddWithValue("@invoice", invoice));

        if (sale.Rows.Count == 0) return "Receipt not found.";

        DataRow row = sale.Rows[0];
        StringBuilder text = new StringBuilder();
        text.AppendLine("====================================================");
        text.AppendLine("                 NEXAMART POS");
        text.AppendLine("        Retail Sales & Inventory System");
        text.AppendLine("====================================================");
        text.AppendLine("Invoice   : " + invoice);
        text.AppendLine("Date      : " + Convert.ToDateTime(row["SaleDate"]).ToString("dd MMM yyyy HH:mm"));
        text.AppendLine("Customer  : " + row["Customer"]);
        text.AppendLine("Phone     : " + row["Phone"]);
        text.AppendLine("Cashier   : " + row["Cashier"]);
        text.AppendLine("Payment   : " + row["PaymentMethod"]);
        text.AppendLine("----------------------------------------------------");
        text.AppendLine(string.Format("{0,-26} {1,4} {2,10} {3,11}", "ITEM", "QTY", "PRICE", "TOTAL"));
        text.AppendLine("----------------------------------------------------");

        DataTable items = Database.Query("SELECT ProductName, Quantity, UnitPrice, LineTotal FROM SaleItems WHERE SaleId = @id",
            command => command.Parameters.AddWithValue("@id", row["Id"]));
        foreach (DataRow item in items.Rows)
        {
            text.AppendLine(string.Format("{0,-26} {1,4} {2,10} {3,11}",
                Truncate(item["ProductName"].ToString(), 26),
                item["Quantity"],
                Convert.ToDecimal(item["UnitPrice"]).ToString("N2"),
                Convert.ToDecimal(item["LineTotal"]).ToString("N2")));
        }

        text.AppendLine("----------------------------------------------------");
        text.AppendLine(string.Format("{0,41} {1,11}", "Subtotal", Convert.ToDecimal(row["SubTotal"]).ToString("N2")));
        text.AppendLine(string.Format("{0,41} {1,11}", "Discount", Convert.ToDecimal(row["Discount"]).ToString("N2")));
        text.AppendLine(string.Format("{0,41} {1,11}", "VAT 16%", Convert.ToDecimal(row["Tax"]).ToString("N2")));
        text.AppendLine("====================================================");
        text.AppendLine(string.Format("{0,41} {1,11}", "TOTAL (KSh)", Convert.ToDecimal(row["Total"]).ToString("N2")));
        text.AppendLine("====================================================");
        text.AppendLine();
        text.AppendLine("   Thank you for shopping with NexaMart.");
        text.AppendLine("   Goods sold are not returnable without receipt.");
        return text.ToString();
    }

    private static string Truncate(string value, int length)
    {
        return value.Length <= length ? value : value.Substring(0, length - 2) + "..";
    }
}

public sealed class HelpForm : Form
{
    public HelpForm()
    {
        Text = "NexaMart POS - User Guide";
        ClientSize = new Size(700, 560);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;

        TextBox guide = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 10F),
            BackColor = Color.FromArgb(250, 251, 253),
            Text = GuideText
        };
        Controls.Add(guide);
    }

    private const string GuideText = @"NEXAMART POS - USER GUIDE
=========================

WHAT PROBLEM DOES THIS SOLVE?
A small retail shop loses money when sales are written on paper: totals are
miscalculated, stock runs out without warning and there is no audit trail.
NexaMart POS records every sale as a database transaction, reduces stock
automatically and produces a receipt and reports.

GETTING STARTED
1. Dashboard    - KPI cards, 7-day sales chart and recent transactions.
2. New Sale     - search a product, add it to the cart, set quantity,
                  choose customer and payment method, then Complete Sale.
3. Products     - add/edit products, filter by category, see low-stock rows.
4. Receive Stock - post a supplier delivery; stock levels and movement log
                  are updated in the same transaction.
5. Customers    - maintain customer records and view purchase history.
6. Sales History - filter sales by date and view line items or receipts.
7. Report Center - sales, product and inventory reports via the tree view.

KEYBOARD SHORTCUTS
Ctrl+N  New Sale          Ctrl+P  Products
Ctrl+R  Receive Stock     Ctrl+H  Sales History
Ctrl+U  Customers         Ctrl+G  Report Center
Alt+F4  Exit

TRANSACTION SAFETY
A sale writes the Sales header, SaleItems rows, StockMovements rows and the
product stock update inside ONE SQLite transaction. If stock is insufficient
or any insert fails, the transaction is rolled back so the database never
contains a half-finished sale.

DATA STORAGE
A local SQLite relational database is created automatically on first run at:
    <application folder>\Data\nexamart.db
Tables: Categories, Products, Customers, Sales, SaleItems, StockMovements.
Foreign keys and CHECK constraints are enforced by SQLite.

TIPS
- Double-click a product in Point of Sale to add it to the cart.
- Edit the quantity cell in the cart; totals recalculate immediately.
- Orange rows in Products mean stock is at or below the reorder level.
- Delete is blocked for records that are referenced by past transactions.
";
}
