using System;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class ProductEditForm : Form
{
    private readonly Product _product;
    private readonly TextBox _name = new TextBox { Font = Theme.UiFont, Width = 320 };
    private readonly TextBox _sku = new TextBox { Font = Theme.UiFont, Width = 160 };
    private readonly TextBox _barcode = new TextBox { Font = Theme.UiFont, Width = 160 };
    private readonly ComboBox _category = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 180 };
    private readonly ComboBox _department = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 180 };
    private readonly ComboBox _taxCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 180 };
    private readonly ComboBox _unit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 120 };
    private readonly NumericUpDown _price = NumericBox();
    private readonly NumericUpDown _cost = NumericBox();
    private readonly NumericUpDown _stock = IntBox();
    private readonly NumericUpDown _reorder = IntBox();
    private readonly NumericUpDown _deposit = NumericBox();
    private readonly NumericUpDown _minAge = IntBox(0, 99);
    private readonly CheckBox _weighted = new CheckBox { Text = "Weighted item", AutoSize = true };
    private readonly CheckBox _ageRestricted = new CheckBox { Text = "Age restricted", AutoSize = true };
    private readonly CheckBox _snap = new CheckBox { Text = "SNAP eligible", AutoSize = true, Checked = true };
    private readonly CheckBox _active = new CheckBox { Text = "Active", AutoSize = true, Checked = true };
    private readonly ComboBox _icon = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 160 };

    public ProductEditForm(Product product = null)
    {
        _product = product;
        Text = product == null ? "Add Product" : "Edit Product - " + product.Name;
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(760, 620);
        MinimumSize = new Size(700, 560);
        BackColor = Color.White;
        Font = Theme.UiFont;
        BuildInterface();
        LoadData();
    }

    private static NumericUpDown NumericBox() => new NumericUpDown { Minimum = 0, Maximum = 1000000, DecimalPlaces = 2, Font = Theme.UiFont, Width = 140 };
    private static NumericUpDown IntBox(decimal min = 0, decimal max = 1000000) => new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = 0, Font = Theme.UiFont, Width = 140 };

    private void BuildInterface()
    {
        Panel content = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(24, 20, 24, 70) };
        int y = 10;
        AddSection(content, "Identity", ref y);
        AddRow(content, "Product name *", _name, ref y);
        AddRow(content, "SKU *", _sku, ref y);
        AddRow(content, "Barcode / UPC", _barcode, ref y);
        AddRow(content, "Category", _category, ref y);
        AddRow(content, "Department", _department, ref y);
        AddRow(content, "Icon", _icon, ref y);
        y += 6; AddSection(content, "Pricing & Tax", ref y);
        AddRow(content, "Selling price", _price, ref y);
        AddRow(content, "Cost price", _cost, ref y);
        AddRow(content, "Tax category", _taxCategory, ref y);
        AddRow(content, "Deposit amount", _deposit, ref y);
        y += 6; AddSection(content, "Inventory & Compliance", ref y);
        AddRow(content, "Units in stock", _stock, ref y);
        AddRow(content, "Reorder level", _reorder, ref y);
        AddRow(content, "Unit", _unit, ref y);
        AddCheckRow(content, _weighted, _active, ref y);
        AddCheckRow(content, _ageRestricted, _snap, ref y);
        AddRow(content, "Minimum age", _minAge, ref y);

        Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252) };
        Button save = Theme.ActionButton("Save Product", "add", true); save.Location = new Point(24, 10); save.Click += Save;
        Button cancel = Theme.ActionButton("Cancel", "exit"); cancel.Location = new Point(146, 10); cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        footer.Controls.AddRange(new Control[] { save, cancel });
        Controls.Add(content); Controls.Add(footer);
    }

    private static void AddSection(Panel panel, string text, ref int y)
    {
        panel.Controls.Add(new Label { Text = text.ToUpperInvariant(), Font = Theme.SectionFont, ForeColor = Theme.Muted, Location = new Point(24, y), AutoSize = true });
        y += 24;
    }
    private static void AddRow(Panel panel, string caption, Control control, ref int y)
    {
        panel.Controls.Add(new Label { Text = caption, Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(24, y + 4), AutoSize = true });
        control.Location = new Point(220, y);
        panel.Controls.Add(control);
        y += 36;
    }
    private static void AddCheckRow(Panel panel, CheckBox a, CheckBox b, ref int y)
    {
        a.Location = new Point(220, y + 2); b.Location = new Point(380, y + 2);
        panel.Controls.Add(a); panel.Controls.Add(b);
        y += 34;
    }

    private void LoadData()
    {
        _category.DataSource = Database.Query("SELECT Id, Name FROM Categories ORDER BY Name"); _category.DisplayMember = "Name"; _category.ValueMember = "Id";
        _department.DataSource = Database.Query("SELECT Id, Name FROM Departments ORDER BY Name"); _department.DisplayMember = "Name"; _department.ValueMember = "Id";
        _taxCategory.DataSource = Database.Query("SELECT Id, Name FROM TaxCategories ORDER BY Id"); _taxCategory.DisplayMember = "Name"; _taxCategory.ValueMember = "Id";
        _unit.Items.AddRange(new object[] { "each", "kg", "lb", "oz", "pack", "case" });
        _icon.Items.AddRange(new object[] { "product", "drink", "snack", "grocery", "care", "home", "stationery", "tech", "fresh" });

        if (_product == null)
        {
            _price.Value = 100; _cost.Value = 60; _reorder.Value = 5; _icon.SelectedIndex = 0; _unit.SelectedIndex = 0;
            if (_category.Items.Count > 0) _category.SelectedIndex = 0;
            if (_department.Items.Count > 0) _department.SelectedIndex = 0;
            if (_taxCategory.Items.Count > 0) _taxCategory.SelectedIndex = 0;
            return;
        }

        _name.Text = _product.Name; _sku.Text = _product.Sku; _barcode.Text = _product.Barcode;
        _category.SelectedValue = _product.CategoryId; _department.SelectedValue = _product.DepartmentId; _taxCategory.SelectedValue = _product.TaxCategoryId;
        _price.Value = _product.Price; _cost.Value = _product.Cost; _stock.Value = _product.StockLevel; _reorder.Value = _product.ReorderLevel;
        _deposit.Value = _product.DepositAmount; _minAge.Value = Math.Max(0, Math.Min(99, _product.MinAge));
        _weighted.Checked = _product.IsWeighted; _ageRestricted.Checked = _product.IsAgeRestricted; _snap.Checked = _product.IsSnapEligible; _active.Checked = _product.IsActive;
        _unit.SelectedItem = string.IsNullOrWhiteSpace(_product.Unit) ? "each" : _product.Unit; if (_unit.SelectedIndex < 0) _unit.SelectedIndex = 0;
        _icon.SelectedItem = _product.ImageKey; if (_icon.SelectedIndex < 0) _icon.SelectedIndex = 0;
    }

    private void Save(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_name.Text) || string.IsNullOrWhiteSpace(_sku.Text))
        { MessageBox.Show("Name and SKU are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        try
        {
            string sql = _product == null
                ? @"INSERT INTO Products(Name,Sku,Barcode,CategoryId,DepartmentId,TaxCategoryId,Unit,IsWeighted,IsAgeRestricted,MinAge,IsSnapEligible,DepositAmount,IsActive,Price,Cost,StockLevel,ReorderLevel,ImageKey)
                    VALUES(@n,@s,@b,@c,@d,@t,@u,@w,@ar,@ma,@snap,@dep,@act,@p,@co,@st,@r,@i)"
                : @"UPDATE Products SET Name=@n,Sku=@s,Barcode=@b,CategoryId=@c,DepartmentId=@d,TaxCategoryId=@t,Unit=@u,IsWeighted=@w,IsAgeRestricted=@ar,MinAge=@ma,IsSnapEligible=@snap,DepositAmount=@dep,IsActive=@act,Price=@p,Cost=@co,StockLevel=@st,ReorderLevel=@r,ImageKey=@i WHERE Id=@id";
            Database.Execute(sql, cmd =>
            {
                cmd.Parameters.AddWithValue("@n", _name.Text.Trim());
                cmd.Parameters.AddWithValue("@s", _sku.Text.Trim().ToUpperInvariant());
                cmd.Parameters.AddWithValue("@b", (_barcode.Text ?? "").Trim());
                cmd.Parameters.AddWithValue("@c", _category.SelectedValue ?? 1);
                cmd.Parameters.AddWithValue("@d", _department.SelectedValue ?? 1);
                cmd.Parameters.AddWithValue("@t", _taxCategory.SelectedValue ?? 1);
                cmd.Parameters.AddWithValue("@u", _unit.SelectedItem?.ToString() ?? "each");
                cmd.Parameters.AddWithValue("@w", _weighted.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue("@ar", _ageRestricted.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue("@ma", Convert.ToInt32(_minAge.Value));
                cmd.Parameters.AddWithValue("@snap", _snap.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue("@dep", _deposit.Value);
                cmd.Parameters.AddWithValue("@act", _active.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue("@p", _price.Value);
                cmd.Parameters.AddWithValue("@co", _cost.Value);
                cmd.Parameters.AddWithValue("@st", Convert.ToInt32(_stock.Value));
                cmd.Parameters.AddWithValue("@r", Convert.ToInt32(_reorder.Value));
                cmd.Parameters.AddWithValue("@i", _icon.Text);
                if (_product != null) cmd.Parameters.AddWithValue("@id", _product.Id);
            });
            AuditService.Log("Product", _product?.Id.ToString() ?? _sku.Text.Trim().ToUpperInvariant(), _product == null ? "Create" : "Update", AppSession.CashierName);
            DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex) { MessageBox.Show("Product could not be saved.\n\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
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
    private readonly DataRow _sale;
    private readonly long _saleId;
    private readonly string _receiptText;
    private readonly Bitmap _qr;
    private readonly Bitmap _receiptImage;
    private Bitmap _thermalImage;

    public ReceiptForm(string invoice)
    {
        Text = "Receipt - " + invoice;
        ClientSize = new Size(560, 680);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(480, 540);
        BackColor = Color.White;

        DataTable sale = Database.Query(@"SELECT s.*, c.Name AS Customer, c.Phone AS Phone
                                          FROM Sales s JOIN Customers c ON c.Id = s.CustomerId
                                          WHERE s.InvoiceNo = @invoice",
            command => command.Parameters.AddWithValue("@invoice", invoice));

        if (sale.Rows.Count == 0)
        {
            Controls.Add(new Label { Text = "Receipt not found.", Dock = DockStyle.Fill, Font = Theme.UiFont, TextAlign = ContentAlignment.MiddleCenter });
            return;
        }

        _sale = sale.Rows[0];
        _saleId = Convert.ToInt64(_sale["Id"]);
        _receiptText = BuildReceipt(_sale, PosSaleService.GetPaymentsForSale(_saleId));
        _qr = QrService.Encode(QrService.ReceiptPayload(_sale), 6);
        _receiptImage = QrService.ReceiptImage(_receiptText, invoice, _qr);
        _thermalImage = QrService.ThermalReceiptImage(_receiptText, invoice, _qr);

        Panel top = new Panel { Dock = DockStyle.Top, Height = 250, BackColor = Color.White, Padding = new Padding(16, 12, 16, 12) };
        PictureBox picture = new PictureBox
        {
            Image = _qr,
            SizeMode = PictureBoxSizeMode.Zoom,
            Location = new Point(16, 12),
            Size = new Size(160, 160)
        };
        Label verify = new Label
        {
            Text = "Scan this QR to verify the receipt.\n\n" + QrService.ReceiptPayload(_sale),
            Font = Theme.SmallFont,
            ForeColor = Theme.Text,
            Location = new Point(190, 18),
            MaximumSize = new Size(340, 110),
            AutoSize = true
        };
        Button save = Theme.ActionButton("Save Receipt PNG", "report");
        save.Location = new Point(190, 152);
        save.Click += SaveReceipt;
        Button print = Theme.ActionButton("Print", "receipt");
        print.Location = new Point(348, 152);
        print.Click += PrintReceipt;
        Button close = Theme.ActionButton("Close", "exit");
        close.Location = new Point(190, 198);
        close.Click += (s, e) => Close();
        top.Controls.AddRange(new Control[] { picture, verify, save, print, close });
        Controls.Add(top);

        TextBox receipt = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Dock = DockStyle.Fill,
            Font = Theme.MonoFont,
            BackColor = Color.FromArgb(250, 251, 253),
            Text = _receiptText
        };
        Controls.Add(receipt);
    }

    private void SaveReceipt(object sender, EventArgs e)
    {
        string invoice = _sale["InvoiceNo"].ToString();
        using SaveFileDialog dialog = new SaveFileDialog
        {
            Filter = "PNG image|*.png",
            FileName = "Receipt_" + invoice + ".png"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Bitmap image = _thermalImage ?? _receiptImage;
            image.Save(dialog.FileName, ImageFormat.Png);
            MessageBox.Show("Receipt saved as a PNG with its verification QR code.",
                "Receipt Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show("Could not save the receipt.\n\n" + exception.Message,
                "Save Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void PrintReceipt(object sender, EventArgs e)
    {
        string invoice = _sale["InvoiceNo"].ToString();
        if (_thermalImage == null)
            _thermalImage = QrService.ThermalReceiptImage(_receiptText, invoice, _qr);

        using PrintDocument document = new PrintDocument { DocumentName = "Receipt " + invoice };
        document.DefaultPageSettings.PaperSize = new PaperSize("58mmThermal", 228, 500);
        document.PrintPage += (sender2, args) =>
        {
            RectangleF bounds = args.PageBounds;
            float scale = Math.Min(bounds.Width / (float)_thermalImage.Width, bounds.Height / (float)_thermalImage.Height);
            int width = (int)(_thermalImage.Width * scale);
            int height = (int)(_thermalImage.Height * scale);
            int x = (int)(bounds.X + (bounds.Width - width) / 2);
            int y = (int)(bounds.Y + (bounds.Height - height) / 2);
            args.Graphics.DrawImage(_thermalImage, new Rectangle(x, y, width, height));
        };
        using PrintDialog dialog = new PrintDialog { Document = document };
        try
        {
            if (dialog.ShowDialog(this) == DialogResult.OK) document.Print();
        }
        catch (Exception exception)
        {
            MessageBox.Show("Could not print the receipt.\n\n" + exception.Message,
                "Print Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static List<PaymentLine> SalePayments(DataRow row)
    {
        List<PaymentLine> payments = PosSaleService.GetPaymentsForSale(Convert.ToInt64(row["Id"]));
        if (payments.Count > 0) return payments;

        // Sales recorded before the Payments table existed only carry a summary.
        return new List<PaymentLine>
        {
            new PaymentLine
            {
                Method = row["PaymentMethod"].ToString(),
                Amount = Convert.ToDecimal(row["Total"]),
                Tendered = Convert.ToDecimal(row["Total"]),
                Change = 0m
            }
        };
    }

    private static string BuildReceipt(DataRow row, List<PaymentLine> payments)
    {
        string invoice = row["InvoiceNo"].ToString();
        List<PaymentLine> lines = payments.Count > 0 ? payments : SalePayments(row);
        string paymentSummary = lines.Count == 1
            ? lines[0].Method
            : string.Join(" + ", lines.Select(payment => payment.Method).Distinct());

        StringBuilder text = new StringBuilder();
        text.AppendLine("====================================================");
        text.AppendLine(LocaleService.ShopName.ToUpperInvariant() + " POS");
        text.AppendLine("       NexaMart Retail");
        text.AppendLine("====================================================");
        text.AppendLine("Shop      : " + LocaleService.ShopName);
        text.AppendLine("Tax ID     : " + LocaleService.TaxId);
        text.AppendLine("Invoice   : " + invoice);
        text.AppendLine("Date      : " + LocaleService.FormatDateTime(Convert.ToDateTime(row["SaleDate"])));
        text.AppendLine("Cashier   : " + row["Cashier"]);
        text.AppendLine("Customer  : " + row["Customer"]);
        text.AppendLine("Phone     : " + row["Phone"]);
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
                Convert.ToDecimal(item["UnitPrice"]).ToString("N2", System.Globalization.CultureInfo.CurrentCulture),
                Convert.ToDecimal(item["LineTotal"]).ToString("N2", System.Globalization.CultureInfo.CurrentCulture)));
        }

        text.AppendLine("----------------------------------------------------");
        text.AppendLine(string.Format("{0,41} {1,11}", "Subtotal", Convert.ToDecimal(row["SubTotal"]).ToString("N2")));
        text.AppendLine(string.Format("{0,41} {1,11}", "Discount", Convert.ToDecimal(row["Discount"]).ToString("N2")));
        text.AppendLine(string.Format("{0,41} {1,11}", LocaleService.TaxLabel, Convert.ToDecimal(row["Tax"]).ToString("N2")));
        text.AppendLine("====================================================");
        text.AppendLine(string.Format("{0,41} {1,11}", "TOTAL", Convert.ToDecimal(row["Total"]).ToString("N2", System.Globalization.CultureInfo.CurrentCulture)));
        text.AppendLine("====================================================");
        text.AppendLine();
        text.AppendLine("Payment   : " + paymentSummary);
        foreach (PaymentLine payment in lines)
        {
            text.AppendLine(string.Format("{0,-12} {1,11} Tendered {2,11} Change {3,8}",
                Truncate(payment.Method, 12),
                LocaleService.Money(payment.Amount),
                LocaleService.Money(payment.Tendered),
                LocaleService.Money(payment.Change)));
        }
        text.AppendLine("Change Due: " + LocaleService.Money(lines.Sum(payment => payment.Change)));
        text.AppendLine("====================================================");
        text.AppendLine();
        text.AppendLine(LocaleService.ReceiptFooter);
        text.AppendLine("   Goods sold are not returnable without receipt.");
        return text.ToString();
    }

    private static string Truncate(string value, int length)
    {
        return value.Length <= length ? value : value.Substring(0, length - 2) + "..";
    }
}

public sealed class ItemQrForm : Form
{
    private readonly Bitmap _label;
    private readonly Product _product;

    public ItemQrForm(Product product)
    {
        _product = product;
        Text = "Item QR Label - " + product.Name;
        ClientSize = new Size(380, 450);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        BackColor = Color.White;
        Font = Theme.UiFont;

        Bitmap qr = QrService.Encode(QrService.ItemPayload(product), 7);
        _label = QrService.ItemLabel(product, qr);

        PictureBox picture = new PictureBox
        {
            Image = _label,
            SizeMode = PictureBoxSizeMode.Zoom,
            Location = new Point(28, 16),
            Size = new Size(320, 360)
        };
        Button save = Theme.ActionButton("Save Label PNG", "report");
        save.Location = new Point(34, 386);
        save.Click += SaveLabel;
        Button close = Theme.ActionButton("Close", "exit");
        close.Location = new Point(196, 386);
        close.Click += (s, e) => Close();
        Controls.AddRange(new Control[] { picture, save, close });
    }

    private void SaveLabel(object sender, EventArgs e)
    {
        using SaveFileDialog dialog = new SaveFileDialog
        {
            Filter = "PNG image|*.png",
            FileName = "QR_" + _product.Sku + ".png"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _label.Save(dialog.FileName, ImageFormat.Png);
            MessageBox.Show("Item QR label saved. Print it and scan it at the POS.",
                "Label Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show("Could not save the label.\n\n" + exception.Message,
                "Save Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

public sealed class HelpForm : Form
{
    public HelpForm()
    {
        Text = "NexaMart POS - User Guide";
        ClientSize = new Size(700, 560);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(560, 460);
        BackColor = Color.White;

        TextBox guide = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            Dock = DockStyle.Fill,
            Font = Theme.Sans(10F),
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
2. New Sale     - scan/search a product or tap a quick tile, use the +/- buttons
                  to set quantity, choose the customer, press F2 and take the
                  payment (single or split). Press Hold Sale to park a ticket.
3. Products     - add/edit products, filter by category, see low-stock rows.
4. Receive Stock - post a supplier delivery; stock levels and movement log
                  are updated in the same transaction.
5. Customers    - maintain customer records and view purchase history.
6. Sales History - filter sales by date and view line items or receipts.
7. Report Center - sales, product and inventory reports via the tree view.
8. QR Scanning   - point a QR scanner at the scan box and press Enter, use
                    ""From Image"" to decode a QR file, or type the SKU directly.
9. QR Labels     - select a product and press ""Item QR"" to print/save a label.
10. Receipt QR   - completed sales show a signed QR receipt you can save or print.

KEYBOARD SHORTCUTS
Ctrl+N  New Sale          Ctrl+P  Products
Ctrl+R  Receive Stock     Ctrl+H  Sales History
Ctrl+U  Customers         Ctrl+G  Report Center
F3      Focus scan box    F2      Complete sale (in Point of Sale)
Delete  Remove selected cart line
Alt+F4  Exit

TRANSACTION SAFETY
A sale writes the Sales header, SaleItems rows, Payments rows, StockMovements
rows and the product stock update inside ONE SQLite transaction. If stock is
insufficient or any insert fails, the transaction is rolled back so the database
never contains a half-finished sale.

SPLIT PAYMENTS
One sale can be paid with several methods at once (for example part cash and
part mobile money). Open the payment step with F2, choose a method, enter the
amount and tap ""ADD PAYMENT"". Repeat for each method, or tap ""Exact"" to enter
the remaining balance. The receipt prints a payment breakdown and the change
due.

CHANGE DUE
When cash is tendered above the total, the payment step calculates and displays
the change due in a large touch-friendly typeface.

HELD SALES
A cashier can press ""Hold Sale"" to park the current ticket (in the database, not
memory), serve the next customer and later open ""Held Sales"" to resume or delete
it. Stock is only deducted when the resumed sale is finally completed.

STOCK OVERRIDE
Selling more units than are on the shelf is blocked during checkout. Only the
Admin cashier may approve an override; every override is written to the
StockOverrides audit table.

DATA STORAGE
A local SQLite relational database is created automatically on first run at:
    <application folder>\Data\nexamart.db
Tables: Categories, Products, Customers, Sales, SaleItems, Payments,
StockMovements, HeldSales, HeldSaleItems, StockOverrides, Settings.
Foreign keys and CHECK constraints are enforced by SQLite.

RECEIPTS
Every completed sale prints (or saves as PNG) a 58mm thermal receipt rendered
through PrintDocument. It contains the shop name, tax ID, invoice, date/time,
cashier, customer, line items, subtotal, discount, tax, total, payment
breakdown, change due and the thank-you footer. Money and dates use the local
locale service.

TIPS
- Double-click a product in Point of Sale to add it to the cart.
- Most QR scanners behave like a keyboard: just focus the scan box and scan.
- Receipt QR codes contain the invoice, date, total and a SHA-256 fingerprint.
- Edit the quantity cell in the cart; totals recalculate immediately.
- Orange rows in Products mean stock is at or below the reorder level.
- Delete is blocked for records that are referenced by past transactions.
";
}
