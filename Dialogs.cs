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
    private readonly Button _newCategory = new Button { Text = "New...", Font = Theme.SmallFont, AutoSize = true, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Color.White, Cursor = Cursors.Hand };
    private readonly ComboBox _taxCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 180 };
    private readonly ComboBox _unit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 120 };
    private readonly NumericUpDown _price = NumericBox();
    private readonly NumericUpDown _cost = NumericBox();
    private readonly NumericUpDown _stock = IntBox();
    private readonly NumericUpDown _reorder = IntBox();
    private readonly NumericUpDown _deposit = NumericBox();
    private readonly NumericUpDown _minAge = IntBox(0, 99);
    private readonly CheckBox _weighted = new CheckBox { Text = LocaleService.T("dialogs.product.weightedItem", "Weighted item"), AutoSize = true };
    private readonly CheckBox _ageRestricted = new CheckBox { Text = LocaleService.T("dialogs.product.ageRestricted", "Age restricted"), AutoSize = true };
    private readonly CheckBox _snap = new CheckBox { Text = LocaleService.T("dialogs.product.snapEligible", "SNAP eligible"), AutoSize = true, Checked = true };
    private readonly CheckBox _active = new CheckBox { Text = LocaleService.T("dialogs.product.active", "Active"), AutoSize = true, Checked = true };
    private readonly ComboBox _icon = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 160 };

    public ProductEditForm(Product product = null)
    {
        _product = product;
        Text = product == null ? LocaleService.T("dialogs.product.addTitle", "Add Product") : LocaleService.T("dialogs.product.editTitle", "Edit Product - ") + product.Name;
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
        AddSection(content, LocaleService.T("dialogs.product.identity", "Identity"), ref y);
        AddRow(content, LocaleService.T("dialogs.product.name", "Product name *"), _name, ref y);
        AddRow(content, LocaleService.T("dialogs.product.sku", "SKU *"), _sku, ref y);
        AddRow(content, LocaleService.T("dialogs.product.barcode", "Barcode / UPC"), _barcode, ref y);
        AddCategoryRow(content, ref y);
        AddRow(content, LocaleService.T("dialogs.product.icon", "Icon"), _icon, ref y);
        y += 6; AddSection(content, LocaleService.T("dialogs.product.pricingTax", "Pricing & Tax"), ref y);
        AddRow(content, LocaleService.T("dialogs.product.sellingPrice", "Selling price"), _price, ref y);
        AddRow(content, LocaleService.T("dialogs.product.costPrice", "Cost price"), _cost, ref y);
        AddRow(content, LocaleService.T("dialogs.product.taxCategory", "Tax category"), _taxCategory, ref y);
        AddRow(content, LocaleService.T("dialogs.product.depositAmount", "Deposit amount"), _deposit, ref y);
        y += 6; AddSection(content, LocaleService.T("dialogs.product.inventoryCompliance", "Inventory & Compliance"), ref y);
        AddRow(content, LocaleService.T("dialogs.product.unitsInStock", "Units in stock"), _stock, ref y);
        AddRow(content, LocaleService.T("dialogs.product.reorderLevel", "Reorder level"), _reorder, ref y);
        AddRow(content, LocaleService.T("dialogs.product.unit", "Unit"), _unit, ref y);
        AddCheckRow(content, _weighted, _active, ref y);
        AddCheckRow(content, _ageRestricted, _snap, ref y);
        AddRow(content, LocaleService.T("dialogs.product.minimumAge", "Minimum age"), _minAge, ref y);

        Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252) };
        Button save = Theme.ActionButton(LocaleService.T("dialogs.product.save", "Save Product"), "add", true); save.Location = new Point(24, 10); save.Click += Save;
        Button cancel = Theme.ActionButton(LocaleService.T("dialogs.common.cancel", "Cancel"), "exit"); cancel.Location = new Point(146, 10); cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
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

    private void AddCategoryRow(Panel panel, ref int y)
    {
        panel.Controls.Add(new Label { Text = LocaleService.T("dialogs.product.category", "Category"), Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(24, y + 4), AutoSize = true });
        _category.Location = new Point(220, y);
        _newCategory.Location = new Point(410, y - 1);
        _newCategory.Click += (s, e) => CreateCategory();
        panel.Controls.Add(_category);
        panel.Controls.Add(_newCategory);
        y += 36;
    }
    private static void AddCheckRow(Panel panel, CheckBox a, CheckBox b, ref int y)
    {
        a.Location = new Point(220, y + 2); b.Location = new Point(380, y + 2);
        panel.Controls.Add(a); panel.Controls.Add(b);
        y += 34;
    }

    private void LoadCategories(int? selectId = null)
    {
        object previous = selectId.HasValue ? (object)selectId.Value : _category.SelectedValue;
        DataTable categories = Database.Query("SELECT Id, Name FROM Categories ORDER BY Name");
        _category.DataSource = categories;
        _category.DisplayMember = "Name";
        _category.ValueMember = "Id";
        if (previous != null)
        {
            try { _category.SelectedValue = Convert.ToInt32(previous); } catch { }
        }
        if (_category.SelectedIndex < 0 && _category.Items.Count > 0) _category.SelectedIndex = 0;
    }

    private void CreateCategory()
    {
        using Form prompt = new Form
        {
            Text = "New Category",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(360, 150),
            MinimizeBox = false,
            MaximizeBox = false,
            BackColor = Color.White,
            Font = Theme.UiFont
        };

        Label label = new Label { Text = "Category name", AutoSize = true, Location = new Point(16, 18), ForeColor = Theme.Muted };
        TextBox nameBox = new TextBox { Location = new Point(16, 42), Width = 320, Font = Theme.UiFont };
        Button save = Theme.ActionButton("Save", "add", true);
        save.Location = new Point(16, 86);
        save.Size = new Size(100, 34);
        Button cancel = Theme.ActionButton("Cancel", "exit");
        cancel.Location = new Point(124, 86);
        cancel.Size = new Size(100, 34);

        save.Click += (s, e) =>
        {
            string name = (nameBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(prompt, "Category name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                object existing = Database.Scalar("SELECT Id FROM Categories WHERE lower(Name)=lower(@n) LIMIT 1",
                    cmd => cmd.Parameters.AddWithValue("@n", name));
                if (existing != null && existing != DBNull.Value)
                {
                    LoadCategories(Convert.ToInt32(existing));
                    prompt.DialogResult = DialogResult.OK;
                    prompt.Close();
                    return;
                }

                Database.Execute("INSERT INTO Categories(Name) VALUES(@n)", cmd => cmd.Parameters.AddWithValue("@n", name));
                object newId = Database.Scalar("SELECT Id FROM Categories WHERE lower(Name)=lower(@n) LIMIT 1",
                    cmd => cmd.Parameters.AddWithValue("@n", name));
                LoadCategories(newId != null && newId != DBNull.Value ? Convert.ToInt32(newId) : (int?)null);
                prompt.DialogResult = DialogResult.OK;
                prompt.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(prompt, "Category could not be saved.\n\n" + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        cancel.Click += (s, e) => { prompt.DialogResult = DialogResult.Cancel; prompt.Close(); };

        prompt.Controls.AddRange(new Control[] { label, nameBox, save, cancel });
        prompt.AcceptButton = save;
        prompt.CancelButton = cancel;
        prompt.ShowDialog(this);
    }

    private void LoadData()
    {
        LoadCategories();
        _taxCategory.DataSource = Database.Query("SELECT Id, Name FROM TaxCategories ORDER BY Id"); _taxCategory.DisplayMember = "Name"; _taxCategory.ValueMember = "Id";
        _unit.Items.AddRange(new object[] { "each", "kg", "lb", "oz", "pack", "case" });
        _icon.Items.AddRange(new object[] { "product", "drink", "snack", "grocery", "care", "home", "stationery", "tech", "fresh" });

        if (_product == null)
        {
            _price.Value = 100; _cost.Value = 60; _reorder.Value = 5; _icon.SelectedIndex = 0; _unit.SelectedIndex = 0;
            if (_category.Items.Count > 0) _category.SelectedIndex = 0;
            if (_taxCategory.Items.Count > 0) _taxCategory.SelectedIndex = 0;
            return;
        }

        _name.Text = _product.Name; _sku.Text = _product.Sku; _barcode.Text = _product.Barcode;
        _category.SelectedValue = _product.CategoryId; _taxCategory.SelectedValue = _product.TaxCategoryId;
        _price.Value = _product.Price; _cost.Value = _product.Cost; _stock.Value = _product.StockLevel; _reorder.Value = _product.ReorderLevel;
        _deposit.Value = _product.DepositAmount; _minAge.Value = Math.Max(0, Math.Min(99, _product.MinAge));
        _weighted.Checked = _product.IsWeighted; _ageRestricted.Checked = _product.IsAgeRestricted; _snap.Checked = _product.IsSnapEligible; _active.Checked = _product.IsActive;
        _unit.SelectedItem = string.IsNullOrWhiteSpace(_product.Unit) ? "each" : _product.Unit; if (_unit.SelectedIndex < 0) _unit.SelectedIndex = 0;
        _icon.SelectedItem = _product.ImageKey; if (_icon.SelectedIndex < 0) _icon.SelectedIndex = 0;
    }

    private void Save(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_name.Text) || string.IsNullOrWhiteSpace(_sku.Text))
        { MessageBox.Show(LocaleService.T("dialogs.product.validationNameSku", "Name and SKU are required."), LocaleService.T("dialogs.common.validation", "Validation"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        try
        {
            string sql = _product == null
                ? @"INSERT INTO Products(Name,Sku,Barcode,CategoryId,DepartmentId,TaxCategoryId,Unit,IsWeighted,IsAgeRestricted,MinAge,IsSnapEligible,DepositAmount,IsActive,Price,Cost,StockLevel,ReorderLevel,ImageKey)
                    VALUES(@n,@s,@b,@c,@d,@t,@u,@w,@ar,@ma,@snap,@dep,@act,@p,@co,@st,@r,@i)"
                : @"UPDATE Products SET Name=@n,Sku=@s,Barcode=@b,CategoryId=@c,DepartmentId=@d,TaxCategoryId=@t,Unit=@u,IsWeighted=@w,IsAgeRestricted=@ar,MinAge=@ma,IsSnapEligible=@snap,DepositAmount=@dep,IsActive=@act,Price=@p,Cost=@co,StockLevel=@st,ReorderLevel=@r,ImageKey=@i WHERE Id=@id";
            Database.Execute(sql, cmd =>
            {
                int categoryId = Convert.ToInt32(_category.SelectedValue ?? 1);
                cmd.Parameters.AddWithValue("@n", _name.Text.Trim());
                cmd.Parameters.AddWithValue("@s", _sku.Text.Trim().ToUpperInvariant());
                cmd.Parameters.AddWithValue("@b", (_barcode.Text ?? "").Trim());
                cmd.Parameters.AddWithValue("@c", categoryId);
                cmd.Parameters.AddWithValue("@d", categoryId); // Department treated as same as Category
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
        catch (Exception ex) { MessageBox.Show(LocaleService.T("dialogs.product.saveFailed", "Product could not be saved.") + "\n\n" + ex.Message, LocaleService.T("dialogs.common.databaseError", "Database Error"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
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
        Text = customer == null ? LocaleService.T("dialogs.customer.addTitle", "Add Customer") : LocaleService.T("dialogs.customer.editTitle", "Edit Customer");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(500, 260);
        BackColor = Color.White;
        Font = Theme.UiFont;

        Panel content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 20, 24, 60) };
        int y = 22;
        AddRow(content, LocaleService.T("dialogs.customer.fullName", "Full name *"), _name, ref y);
        AddRow(content, LocaleService.T("dialogs.customer.phone", "Phone"), _phone, ref y);
        AddRow(content, LocaleService.T("dialogs.customer.email", "Email"), _email, ref y);

        Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252) };
        Button save = Theme.ActionButton(LocaleService.T("dialogs.customer.save", "Save Customer"), "add", true);
        save.Location = new Point(24, 10);
        save.Click += Save;
        Button cancel = Theme.ActionButton(LocaleService.T("dialogs.common.cancel", "Cancel"), "exit");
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
            MessageBox.Show(LocaleService.T("dialogs.customer.nameRequired", "Customer name is required."), LocaleService.T("dialogs.common.validation", "Validation"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
        Text = LocaleService.T("dialogs.receipt.title", "Receipt - ") + invoice;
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
            Controls.Add(new Label { Text = LocaleService.T("dialogs.receipt.notFound", "Receipt not found."), Dock = DockStyle.Fill, Font = Theme.UiFont, TextAlign = ContentAlignment.MiddleCenter });
            return;
        }

        _sale = sale.Rows[0];
        _saleId = Convert.ToInt64(_sale["Id"]);
        _receiptText = BuildReceipt(_sale, PosSaleService.GetPaymentsForSale(_saleId));
        _qr = QrService.Encode(QrService.ReceiptPayload(_sale), 6);
        _receiptImage = QrService.ReceiptImage(_receiptText, invoice, _qr);
        _thermalImage = QrService.ThermalReceiptImage(_receiptText, invoice, _qr);

        Panel top = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Padding = new Padding(16, 12, 16, 12)
        };

        TableLayoutPanel topLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty
        };
        topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        topLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        PictureBox picture = new PictureBox
        {
            Image = _qr,
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(160, 160),
            Margin = new Padding(0, 0, 16, 0),
            Anchor = AnchorStyles.Top | AnchorStyles.Left
        };

        TableLayoutPanel right = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty
        };
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        Label verify = new Label
        {
            Text = LocaleService.T("dialogs.receipt.scanToVerify", "Scan this QR to verify the receipt.") + "\n\n" + QrService.ReceiptPayload(_sale),
            Font = Theme.SmallFont,
            ForeColor = Theme.Text,
            AutoSize = true,
            MaximumSize = new Size(360, 0),
            Margin = new Padding(0, 4, 0, 10),
            Dock = DockStyle.Fill
        };

        FlowLayoutPanel actions = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            WrapContents = true,
            Margin = Padding.Empty
        };

        Button save = Theme.ActionButton(LocaleService.T("dialogs.receipt.savePng", "Save Receipt PNG"), "report");
        save.AutoSize = true;
        save.Margin = new Padding(0, 0, 8, 8);
        save.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        save.Click += SaveReceipt;

        Button print = Theme.ActionButton(LocaleService.T("dialogs.common.print", "Print"), "receipt");
        print.AutoSize = true;
        print.Margin = new Padding(0, 0, 8, 8);
        print.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        print.Click += PrintReceipt;

        Button close = Theme.ActionButton(LocaleService.T("dialogs.common.close", "Close"), "exit");
        close.AutoSize = true;
        close.Margin = new Padding(0, 0, 0, 8);
        close.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        close.Click += (s, e) => Close();

        actions.Controls.Add(save);
        actions.Controls.Add(print);
        actions.Controls.Add(close);
        right.Controls.Add(verify, 0, 0);
        right.Controls.Add(actions, 0, 1);
        topLayout.Controls.Add(picture, 0, 0);
        topLayout.Controls.Add(right, 1, 0);
        top.Controls.Add(topLayout);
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
            Filter = LocaleService.T("dialogs.receipt.pngFilter", "PNG image|*.png"),
            FileName = "Receipt_" + invoice + ".png"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Bitmap image = _thermalImage ?? _receiptImage;
            image.Save(dialog.FileName, ImageFormat.Png);
            MessageBox.Show(LocaleService.T("dialogs.receipt.savedMessage", "Receipt saved as a PNG with its verification QR code."),
                LocaleService.T("dialogs.receipt.savedTitle", "Receipt Saved"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(LocaleService.T("dialogs.receipt.saveFailedMessage", "Could not save the receipt.") + "\n\n" + exception.Message,
                LocaleService.T("dialogs.common.saveFailed", "Save Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void PrintReceipt(object sender, EventArgs e)
    {
        string invoice = _sale["InvoiceNo"].ToString();
        if (_thermalImage == null)
            _thermalImage = QrService.ThermalReceiptImage(_receiptText, invoice, _qr);

        using PrintDocument document = new PrintDocument { DocumentName = LocaleService.T("dialogs.receipt.documentName", "Receipt ") + invoice };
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
            MessageBox.Show(LocaleService.T("dialogs.receipt.printFailedMessage", "Could not print the receipt.") + "\n\n" + exception.Message,
                LocaleService.T("dialogs.common.printFailed", "Print Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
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
        text.AppendLine(LocaleService.ShopName.ToUpperInvariant() + " " + LocaleService.T("dialogs.receipt.pos", "POS"));
        text.AppendLine("       NexaMart Retail");
        text.AppendLine("====================================================");
        text.AppendLine(LocaleService.T("dialogs.receipt.shop", "Shop") + "      : " + LocaleService.ShopName);
        text.AppendLine(LocaleService.T("dialogs.receipt.taxId", "Tax ID") + "     : " + LocaleService.TaxId);
        text.AppendLine(LocaleService.T("dialogs.receipt.invoice", "Invoice") + "   : " + invoice);
        text.AppendLine(LocaleService.T("dialogs.receipt.date", "Date") + "      : " + LocaleService.FormatDateTime(Convert.ToDateTime(row["SaleDate"])));
        text.AppendLine(LocaleService.T("dialogs.receipt.cashier", "Cashier") + "   : " + row["Cashier"]);
        text.AppendLine(LocaleService.T("dialogs.receipt.customer", "Customer") + "  : " + row["Customer"]);
        text.AppendLine(LocaleService.T("dialogs.receipt.phone", "Phone") + "     : " + row["Phone"]);
        text.AppendLine("----------------------------------------------------");
        text.AppendLine(string.Format("{0,-26} {1,4} {2,10} {3,11}", LocaleService.T("dialogs.receipt.item", "ITEM"), LocaleService.T("dialogs.receipt.qty", "QTY"), LocaleService.T("dialogs.receipt.price", "PRICE"), LocaleService.T("dialogs.receipt.totalCol", "TOTAL")));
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
        text.AppendLine(string.Format("{0,41} {1,11}", LocaleService.T("dialogs.receipt.subtotal", "Subtotal"), Convert.ToDecimal(row["SubTotal"]).ToString("N2")));
        text.AppendLine(string.Format("{0,41} {1,11}", LocaleService.T("dialogs.receipt.discount", "Discount"), Convert.ToDecimal(row["Discount"]).ToString("N2")));
        text.AppendLine(string.Format("{0,41} {1,11}", LocaleService.TaxLabel, Convert.ToDecimal(row["Tax"]).ToString("N2")));
        text.AppendLine("====================================================");
        text.AppendLine(string.Format("{0,41} {1,11}", LocaleService.T("dialogs.receipt.total", "TOTAL"), Convert.ToDecimal(row["Total"]).ToString("N2", System.Globalization.CultureInfo.CurrentCulture)));
        text.AppendLine("====================================================");
        text.AppendLine();
        text.AppendLine(LocaleService.T("dialogs.receipt.payment", "Payment") + "   : " + paymentSummary);
        foreach (PaymentLine payment in lines)
        {
            text.AppendLine(string.Format("{0,-12} {1,11} " + LocaleService.T("dialogs.receipt.tendered", "Tendered") + " {2,11} " + LocaleService.T("dialogs.receipt.change", "Change") + " {3,8}",
                Truncate(payment.Method, 12),
                LocaleService.Money(payment.Amount),
                LocaleService.Money(payment.Tendered),
                LocaleService.Money(payment.Change)));
        }
        text.AppendLine(LocaleService.T("dialogs.receipt.changeDue", "Change Due") + ": " + LocaleService.Money(lines.Sum(payment => payment.Change)));
        text.AppendLine("====================================================");
        text.AppendLine();
        text.AppendLine(LocaleService.ReceiptFooter);
        text.AppendLine("   " + LocaleService.T("dialogs.receipt.notReturnable", "Goods sold are not returnable without receipt."));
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
        Text = LocaleService.T("dialogs.itemQr.title", "Item QR Label - ") + product.Name;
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
        Button save = Theme.ActionButton(LocaleService.T("dialogs.itemQr.savePng", "Save Label PNG"), "report");
        save.Location = new Point(34, 386);
        save.Click += SaveLabel;
        Button close = Theme.ActionButton(LocaleService.T("dialogs.common.close", "Close"), "exit");
        close.Location = new Point(196, 386);
        close.Click += (s, e) => Close();
        Controls.AddRange(new Control[] { picture, save, close });
    }

    private void SaveLabel(object sender, EventArgs e)
    {
        using SaveFileDialog dialog = new SaveFileDialog
        {
            Filter = LocaleService.T("dialogs.itemQr.pngFilter", "PNG image|*.png"),
            FileName = "QR_" + _product.Sku + ".png"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _label.Save(dialog.FileName, ImageFormat.Png);
            MessageBox.Show(LocaleService.T("dialogs.itemQr.savedMessage", "Item QR label saved. Print it and scan it at the POS."),
                LocaleService.T("dialogs.itemQr.savedTitle", "Label Saved"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(LocaleService.T("dialogs.itemQr.saveFailedMessage", "Could not save the label.") + "\n\n" + exception.Message,
                LocaleService.T("dialogs.common.saveFailed", "Save Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

public sealed class HelpForm : Form
{
    public HelpForm()
    {
        Text = LocaleService.T("dialogs.help.title", "NexaMart POS - User Guide");
        ClientSize = new Size(920, 700);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(720, 520);
        BackColor = Theme.Background;
        Font = Theme.UiFont;

        Controls.Add(BuildBody());
        Controls.Add(BuildHeader());
    }

    private Control BuildHeader()
    {
        Panel header = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Theme.PrimaryDark, Padding = new Padding(24, 16, 24, 12) };
        Label title = new Label
        {
            Text = LocaleService.T("dialogs.help.heading", "User Guide"),
            Font = Theme.Sans(22F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 14)
        };
        Label subtitle = new Label
        {
            Text = LocaleService.T("dialogs.help.subtitle", "Quick reference for sign-in, checkout, inventory, reports, and settings."),
            Font = Theme.SmallFont,
            ForeColor = Color.FromArgb(210, 228, 245),
            AutoSize = true,
            Location = new Point(26, 52)
        };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        return header;
    }

    private Control BuildBody()
    {
        Panel scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Background, Padding = new Padding(20, 16, 20, 20) };

        TableLayoutPanel stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int row = 0;
        void AddSection(string title, IEnumerable<(string Label, string Text)> items)
        {
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(Section(title, items), 0, row++);
        }

        AddSection(LocaleService.T("dialogs.help.gettingStarted", "Getting started"), new[]
        {
            (LocaleService.T("dialogs.help.signInLabel", "Sign in"), LocaleService.T("dialogs.help.signInText", "Use your cashier username and PIN before the workspace opens. Admins can access Reports and approve stock overrides.")),
            (LocaleService.T("dialogs.help.defaultHomeLabel", "Default home"), LocaleService.T("dialogs.help.defaultHomeText", "The app opens on New Sale so checkout is ready at the counter. Use the sidebar to move to other screens.")),
            (LocaleService.T("dialogs.help.signOutLabel", "Sign out"), LocaleService.T("dialogs.help.signOutText", "Use the Sign out button in the top bar to switch users without closing the app."))
        });

        AddSection(LocaleService.T("dialogs.help.pointOfSale", "Point of sale"), new[]
        {
            (LocaleService.T("dialogs.help.scanOrSearchLabel", "Scan or search"), LocaleService.T("dialogs.help.scanOrSearchText", "Scan a QR/barcode or type a product name/SKU. Add items with Enter or by tapping product tiles.")),
            (LocaleService.T("dialogs.help.cartLabel", "Cart"), LocaleService.T("dialogs.help.cartText", "Adjust quantities, remove lines, apply discounts, and select a customer before completing payment.")),
            (LocaleService.T("dialogs.help.holdResumeLabel", "Hold / resume"), LocaleService.T("dialogs.help.holdResumeText", "Park a ticket with Hold Sale and resume it later. Stock is deducted only when the sale is completed.")),
            (LocaleService.T("dialogs.help.paymentsLabel", "Payments"), LocaleService.T("dialogs.help.paymentsText", "Complete sales with single or split tender, including cash/mobile/card/store credit methods configured for the shop."))
        });

        AddSection(LocaleService.T("dialogs.help.inventoryCatalog", "Inventory & catalog"), new[]
        {
            (LocaleService.T("dialogs.help.productsLabel", "Products"), LocaleService.T("dialogs.help.productsText", "Manage catalogue, categories, pricing, stock levels, and low-stock visibility.")),
            (LocaleService.T("dialogs.help.receiveStockLabel", "Receive stock"), LocaleService.T("dialogs.help.receiveStockText", "Post supplier deliveries and keep stock movement history clean.")),
            (LocaleService.T("dialogs.help.stockCountLabel", "Stock count"), LocaleService.T("dialogs.help.stockCountText", "Count physical stock and post variances with an audit trail.")),
            (LocaleService.T("dialogs.help.promotionsLabel", "Promotions"), LocaleService.T("dialogs.help.promotionsText", "Create and manage product specials/discount rules."))
        });

        AddSection(LocaleService.T("dialogs.help.customersSalesReports", "Customers, sales, and reports"), new[]
        {
            (LocaleService.T("dialogs.help.customersLabel", "Customers"), LocaleService.T("dialogs.help.customersText", "Maintain customer records and review purchase history.")),
            (LocaleService.T("dialogs.help.salesHistoryLabel", "Sales history"), LocaleService.T("dialogs.help.salesHistoryText", "Filter completed sales, inspect line items, and reopen receipts.")),
            (LocaleService.T("dialogs.help.refundsLabel", "Refunds"), LocaleService.T("dialogs.help.refundsText", "Process refunds from Sales History where permitted; actions are recorded.")),
            (LocaleService.T("dialogs.help.reportCenterLabel", "Report Center"), LocaleService.T("dialogs.help.reportCenterText", "Run operational reports by date range and export/print where needed. Reports are admin-gated."))
        });

        AddSection(LocaleService.T("dialogs.help.settingsLocalData", "Settings & local data"), new[]
        {
            (LocaleService.T("dialogs.help.settingsLabel", "Settings"), LocaleService.T("dialogs.help.settingsText", "Choose language and country from locale presets, then adjust currency symbol/code as needed.")),
            (LocaleService.T("dialogs.help.localesLabel", "Locales"), LocaleService.T("dialogs.help.localesText", "Locale presets are loaded from the app's locales/*.json files and saved in local SQLite settings.")),
            (LocaleService.T("dialogs.help.dataStorageLabel", "Data storage"), LocaleService.T("dialogs.help.dataStorageText", "Data is stored locally in <application folder>\\Data\\nexamart.db. Receipts and labels can be printed or saved."))
        });

        AddSection(LocaleService.T("dialogs.help.keyboardShortcuts", "Keyboard shortcuts"), new[]
        {
            (LocaleService.T("dialogs.help.navigationLabel", "Navigation"), LocaleService.T("dialogs.help.navigationText", "Ctrl+N New Sale, Ctrl+P Products, Ctrl+R Receive Stock, Ctrl+H Sales History, Ctrl+U Customers, Ctrl+G Reports.")),
            (LocaleService.T("dialogs.help.checkoutLabel", "Checkout"), LocaleService.T("dialogs.help.checkoutText", "F3 focus scan box, F2 complete sale, Delete remove selected cart line.")),
            (LocaleService.T("dialogs.help.generalLabel", "General"), LocaleService.T("dialogs.help.generalText", "F1 User Guide, Ctrl+S toggle sidebar, Alt+F4 exit."))
        });

        scroll.Controls.Add(stack);
        return scroll;
    }

    private Control Section(string title, IEnumerable<(string Label, string Text)> items)
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Top;
        card.Margin = new Padding(0, 0, 0, 14);
        card.Padding = new Padding(18, 14, 18, 14);
        card.AutoSize = true;
        card.AutoSizeMode = AutoSizeMode.GrowAndShrink;

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 1 + items.Count(),
            Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        Label heading = new Label
        {
            Text = title,
            Font = Theme.Sans(13F, FontStyle.Bold),
            ForeColor = Theme.Ink,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };
        layout.Controls.Add(heading, 0, 0);

        int row = 1;
        foreach ((string Label, string Text) item in items)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(ItemRow(item.Label, item.Text), 0, row++);
        }

        card.Controls.Add(layout);
        return card;
    }

    private static Control ItemRow(string label, string text)
    {
        TableLayoutPanel row = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Margin = new Padding(0, 0, 0, 8),
            Padding = new Padding(0, 0, 0, 8)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        Label lbl = new Label
        {
            Text = label,
            Font = Theme.Sans(9.5F, FontStyle.Bold),
            ForeColor = Theme.PrimaryDark,
            AutoSize = true,
            Margin = new Padding(0, 2, 10, 0)
        };
        Label body = new Label
        {
            Text = text,
            Font = Theme.BodyFont,
            ForeColor = Theme.Ink,
            AutoSize = true,
            MaximumSize = new Size(620, 0),
            Margin = Padding.Empty
        };
        row.Controls.Add(lbl, 0, 0);
        row.Controls.Add(body, 1, 0);
        return row;
    }
}
