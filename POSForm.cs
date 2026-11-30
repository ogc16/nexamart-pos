using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public sealed class POSForm : Form
{
    private readonly List<CartLine> _cart = new List<CartLine>();
    private readonly ListView _products = Theme.CreateListView();
    private readonly TextBox _productSearch = new TextBox { Font = Theme.UiFont, Dock = DockStyle.Fill };
    private readonly TextBox _scanInput = new TextBox
    {
        Font = Theme.UiFont,
        PlaceholderText = "Scan QR or type SKU, press Enter..."
    };
    private readonly Label _scanFeedback = new Label
    {
        Text = "Scanner ready",
        Font = Theme.SmallFont,
        ForeColor = Theme.Muted,
        AutoSize = true
    };
    private readonly DataGridView _cartGrid = new DataGridView();
    private readonly ComboBox _customer = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont };
    private readonly ComboBox _payment = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont };
    private readonly NumericUpDown _discount = new NumericUpDown { Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Font = Theme.UiFont };
    private readonly Label _invoiceLabel = new Label { ForeColor = Color.White, Font = new Font("Segoe UI", 13F, FontStyle.Bold), AutoSize = true };
    private readonly Label _subtotalValue = ValueLabel();
    private readonly Label _discountValue = ValueLabel();
    private readonly Label _taxValue = ValueLabel();
    private readonly Label _totalValue = new Label { Font = Theme.NumberFont, ForeColor = Theme.Accent, AutoSize = true, Text = "KSh 0.00" };
    private bool _refreshing;

    public POSForm()
    {
        Text = "Point of Sale - New Transaction";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        LoadCustomers();
        LoadProducts();
        RefreshCart();
    }

    private static Label ValueLabel()
    {
        return new Label { Font = Theme.UiFont, ForeColor = Theme.Text, AutoSize = true, Text = "KSh 0.00" };
    }

    private void BuildInterface()
    {
        Panel header = new Panel { Dock = DockStyle.Top, Height = 76, Padding = new Padding(20, 14, 0, 0) };
        header.Paint += (sender, e) =>
        {
            using LinearGradientBrush brush = new LinearGradientBrush(
                header.ClientRectangle, Theme.PrimaryDark, Theme.Primary, LinearGradientMode.Horizontal);
            e.Graphics.FillRectangle(brush, header.ClientRectangle);
        };
        long todayCount = Convert.ToInt64(Database.Scalar(
            "SELECT COUNT(*) FROM Sales WHERE InvoiceNo LIKE @prefix",
            command => command.Parameters.AddWithValue("@prefix", "INV-" + DateTime.Today.ToString("yyyyMMdd") + "-%")));
        _invoiceLabel.Text = $"INV-{DateTime.Today:yyyyMMdd}-{(todayCount + 1):D3}";
        Label invoiceCaption = new Label { Text = "INVOICE", ForeColor = Color.FromArgb(190, 218, 238), Font = Theme.SmallFont, Location = new Point(20, 12), AutoSize = true };
        _invoiceLabel.Location = new Point(20, 31);
        Label cashier = new Label { Text = "Cashier: Admin   |   " + DateTime.Now.ToString("dd MMM yyyy"), ForeColor = Color.FromArgb(205, 228, 245), Font = Theme.UiFont, Location = new Point(430, 38), AutoSize = true };
        header.Controls.AddRange(new Control[] { invoiceCaption, _invoiceLabel, cashier });
        Controls.Add(header);

        Panel meta = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(18, 12, 0, 0) };
        Label customerLabel = new Label { Text = "Customer", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(18, 19), AutoSize = true };
        _customer.Location = new Point(82, 13);
        _customer.Size = new Size(230, 30);
        Label paymentLabel = new Label { Text = "Payment", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(340, 19), AutoSize = true };
        _payment.Location = new Point(404, 13);
        _payment.Size = new Size(150, 30);
        _payment.Items.AddRange(new object[] { "Cash", "M-Pesa", "Card" });
        _payment.SelectedIndex = 0;
        Label vat = new Label { Text = "VAT 16% applied to taxable amount", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(590, 19), AutoSize = true };
        meta.Controls.AddRange(new Control[] { customerLabel, _customer, paymentLabel, _payment, vat });
        Controls.Add(meta);

        SplitContainer split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 480,
            BackColor = Theme.Border
        };
        split.Panel1.BackColor = Color.White;
        split.Panel2.BackColor = Theme.Background;

        Panel scanPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 78,
            BackColor = Color.FromArgb(244, 249, 253),
            Padding = new Padding(14, 8, 14, 8)
        };
        Label scanLabel = new Label { Text = "QR Scan", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(14, 12), AutoSize = true };
        _scanInput.Location = new Point(76, 8);
        _scanInput.Size = new Size(300, 30);
        _scanInput.KeyDown += (s, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.Handled = true;
            e.SuppressKeyPress = true;
            ProcessScan(_scanInput.Text);
        };
        _scanFeedback.Location = new Point(14, 46);
        Button decodeImage = Theme.ActionButton("From Image", "search");
        decodeImage.Location = new Point(238, 40);
        decodeImage.Click += (s, e) => ScanFromImage();
        Button itemQr = Theme.ActionButton("Item QR", "product");
        itemQr.Location = new Point(356, 40);
        itemQr.Click += (s, e) => ShowItemQr();
        scanPanel.Controls.AddRange(new Control[] { scanLabel, _scanInput, _scanFeedback, decodeImage, itemQr });
        split.Panel1.Controls.Add(scanPanel);

        Panel searchPanel = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(14, 13, 14, 13) };
        _productSearch.Location = new Point(14, 13);
        _productSearch.Size = new Size(440, 30);
        _productSearch.PlaceholderText = "Search product name or SKU...";
        _productSearch.TextChanged += (s, e) => LoadProducts();
        searchPanel.Controls.Add(_productSearch);
        split.Panel1.Controls.Add(searchPanel);

        _products.Dock = DockStyle.Fill;
        _products.BackColor = Color.White;
        _products.Columns.Add("Product", 210);
        _products.Columns.Add("Price", 100, HorizontalAlignment.Right);
        _products.Columns.Add("Stock", 70, HorizontalAlignment.Right);
        _products.Columns.Add("Category", 130);
        _products.DoubleClick += (s, e) => AddSelectedProduct();
        split.Panel1.Controls.Add(_products);

        Button addButton = Theme.ActionButton("Add selected product to cart", "add", true);
        addButton.Dock = DockStyle.Bottom;
        addButton.Height = 44;
        addButton.FlatAppearance.BorderSize = 0;
        addButton.Click += (s, e) => AddSelectedProduct();
        split.Panel1.Controls.Add(addButton);

        _cartGrid.Dock = DockStyle.Fill;
        Theme.StyleGrid(_cartGrid);
        _cartGrid.ReadOnly = false;
        _cartGrid.AllowUserToAddRows = false;
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Product", Width = 210, ReadOnly = true });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Qty", Width = 60, ReadOnly = false });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unit Price", Width = 110, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Line Total", Width = 110, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _cartGrid.CellValueChanged += CartCellChanged;
        split.Panel2.Controls.Add(_cartGrid);

        Panel totals = new Panel { Dock = DockStyle.Bottom, Height = 150, BackColor = Color.White, Padding = new Padding(18, 12, 18, 8) };
        AddTotalRow(totals, "Subtotal", _subtotalValue, 10);
        AddTotalRow(totals, "Discount", _discountValue, 36);
        AddTotalRow(totals, "VAT (16%)", _taxValue, 62);
        Label discountLabel = new Label { Text = "Discount (KSh)", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(300, 36), AutoSize = true };
        _discount.Location = new Point(400, 31);
        _discount.Size = new Size(110, 28);
        _discount.ValueChanged += (s, e) => RefreshCart();
        totals.Controls.AddRange(new Control[] { discountLabel, _discount });

        Label totalLabel = new Label { Text = "TOTAL", Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Theme.Primary, Location = new Point(10, 96), AutoSize = true };
        _totalValue.Location = new Point(300, 88);
        totals.Controls.AddRange(new Control[] { totalLabel, _totalValue });
        split.Panel2.Controls.Add(totals);

        Panel buttons = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.White, Padding = new Padding(14, 9, 0, 0) };
        Button remove = Theme.ActionButton("Remove Item", "delete");
        remove.Location = new Point(14, 8);
        remove.Click += (s, e) => RemoveSelected();
        Button clear = Theme.ActionButton("Clear Cart", "restock");
        clear.Location = new Point(136, 8);
        clear.Click += (s, e) => { _cart.Clear(); RefreshCart(); };
        Button complete = Theme.ActionButton("Complete Sale", "sale", true);
        complete.Location = new Point(258, 8);
        complete.Click += CompleteSale;
        buttons.Controls.AddRange(new Control[] { remove, clear, complete });
        split.Panel2.Controls.Add(buttons);

        Controls.Add(split);
    }

    private static void AddTotalRow(Panel panel, string caption, Label value, int top)
    {
        Label label = new Label { Text = caption, Font = Theme.UiFont, ForeColor = Theme.Muted, Location = new Point(10, top + 3), AutoSize = true };
        value.Location = new Point(140, top);
        panel.Controls.AddRange(new Control[] { label, value });
    }

    private void LoadCustomers()
    {
        _customer.Items.Clear();
        foreach (Customer customer in Database.GetCustomers()) _customer.Items.Add(customer);
        if (_customer.Items.Count > 0) _customer.SelectedIndex = 0;
    }

    private void LoadProducts()
    {
        _products.Items.Clear();
        foreach (Product product in Database.GetProducts(_productSearch.Text.Trim()))
        {
            ListViewItem item = new ListViewItem(product.Name, product.ImageKey) { Tag = product };
            item.SubItems.Add(Theme.Money(product.Price));
            item.SubItems.Add(product.StockLevel.ToString());
            item.SubItems.Add(product.CategoryName);
            if (product.StockLevel == 0)
            {
                item.ForeColor = Theme.Danger;
                item.SubItems[2].Text = "OUT";
            }
            _products.Items.Add(item);
        }
    }

    private void AddSelectedProduct()
    {
        if (_products.SelectedItems.Count == 0)
        {
            MessageBox.Show("Choose a product from the list first.", "Point of Sale", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        AddProductToCart((Product)_products.SelectedItems[0].Tag);
    }

    private void AddProductToCart(Product product)
    {
        if (product == null)
        {
            SetScanFeedback("Unknown product.", Theme.Danger);
            return;
        }
        if (product.StockLevel <= 0)
        {
            MessageBox.Show(product.Name + " is out of stock.", "Point of Sale", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetScanFeedback(product.Name + " is out of stock.", Theme.Danger);
            return;
        }

        CartLine line = _cart.FirstOrDefault(item => item.ProductId == product.Id);
        if (line == null)
        {
            _cart.Add(new CartLine { ProductId = product.Id, ProductName = product.Name, UnitPrice = product.Price, Quantity = 1 });
        }
        else if (line.Quantity < product.StockLevel)
        {
            line.Quantity++;
        }
        else
        {
            MessageBox.Show("No more stock available for " + product.Name + ".", "Point of Sale", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetScanFeedback("Stock limit reached for " + product.Name + ".", Theme.Danger);
            return;
        }
        RefreshCart();
        SetScanFeedback("Added " + product.Name, Theme.Success);
    }

    private void SetScanFeedback(string message, Color colour)
    {
        _scanFeedback.Text = message;
        _scanFeedback.ForeColor = colour;
    }

    private void ProcessScan(string payload)
    {
        string sku = QrService.SkuFromPayload(payload);
        if (string.IsNullOrWhiteSpace(sku))
        {
            SetScanFeedback("Scan was empty.", Theme.Danger);
            return;
        }

        Product product = Database.GetProductBySku(sku);
        if (product == null)
        {
            SetScanFeedback("No product found for " + sku + ".", Theme.Danger);
            _scanInput.Clear();
            _scanInput.Focus();
            return;
        }

        AddProductToCart(product);
        _scanInput.Clear();
        _scanInput.Focus();
    }

    private void ScanFromImage()
    {
        using OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Open QR code image",
            Filter = "QR image|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            using Bitmap image = new Bitmap(dialog.FileName);
            string payload = QrService.Decode(image);
            if (string.IsNullOrWhiteSpace(payload))
            {
                SetScanFeedback("No QR code found in that image.", Theme.Danger);
                return;
            }
            ProcessScan(payload);
        }
        catch (Exception exception)
        {
            MessageBox.Show("Could not read that image.\n\n" + exception.Message,
                "QR Decode Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowItemQr()
    {
        if (_products.SelectedItems.Count == 0)
        {
            MessageBox.Show("Choose a product first to generate its QR label.",
                "Item QR", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        new ItemQrForm((Product)_products.SelectedItems[0].Tag).ShowDialog(this);
    }

    private void RemoveSelected()
    {
        if (_cartGrid.SelectedRows.Count > 0)
            _cart.RemoveAt(_cartGrid.SelectedRows[0].Index);
        else if (_cartGrid.CurrentCell != null)
            _cart.RemoveAt(_cartGrid.CurrentCell.RowIndex);
        RefreshCart();
    }

    private void CartCellChanged(object sender, DataGridViewCellEventArgs e)
    {
        if (_refreshing || e.ColumnIndex != 1 || e.RowIndex < 0 || e.RowIndex >= _cart.Count) return;

        if (!int.TryParse(_cartGrid.Rows[e.RowIndex].Cells[1].Value?.ToString(), out int quantity) || quantity < 1)
        {
            MessageBox.Show("Quantity must be a whole number of at least 1.", "Invalid quantity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshCart();
            return;
        }

        Product product = Database.GetProducts().FirstOrDefault(p => p.Id == _cart[e.RowIndex].ProductId);
        if (product != null && quantity > product.StockLevel)
        {
            MessageBox.Show($"Only {product.StockLevel} unit(s) of {product.Name} remain.", "Insufficient stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshCart();
            return;
        }

        _cart[e.RowIndex].Quantity = quantity;
        RefreshCart();
    }

    private void RefreshCart()
    {
        _refreshing = true;
        _cartGrid.Rows.Clear();
        foreach (CartLine line in _cart)
        {
            int row = _cartGrid.Rows.Add(line.ProductName, line.Quantity, Theme.Money(line.UnitPrice), Theme.Money(line.LineTotal));
            _cartGrid.Rows[row].Tag = line;
        }
        _refreshing = false;

        decimal subtotal = _cart.Sum(line => line.LineTotal);
        decimal discount = Math.Min(_discount.Value, subtotal);
        decimal taxable = subtotal - discount;
        decimal tax = Math.Round(taxable * 0.16m, 2);

        _subtotalValue.Text = Theme.Money(subtotal);
        _discountValue.Text = Theme.Money(discount);
        _taxValue.Text = Theme.Money(tax);
        _totalValue.Text = Theme.Money(taxable + tax);
    }

    private void CompleteSale(object sender, EventArgs e)
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show("Add at least one item to the cart.", "Point of Sale", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_customer.SelectedItem == null)
        {
            MessageBox.Show("Choose a customer.", "Point of Sale", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Customer customer = (Customer)_customer.SelectedItem;
        decimal subtotal = _cart.Sum(line => line.LineTotal);
        decimal discount = Math.Min(_discount.Value, subtotal);
        decimal taxable = subtotal - discount;
        decimal tax = Math.Round(taxable * 0.16m, 2);
        decimal total = taxable + tax;

        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();

        try
        {
            string invoice = Database.NextInvoice(connection, transaction);
            long saleId;

            using (SqliteCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"INSERT INTO Sales(InvoiceNo, CustomerId, SaleDate, SubTotal, Tax, Discount, Total, PaymentMethod, Cashier)
                                        VALUES(@invoice, @customer, @date, @subtotal, @tax, @discount, @total, @payment, 'Admin');
                                        SELECT last_insert_rowid();";
                command.Parameters.AddWithValue("@invoice", invoice);
                command.Parameters.AddWithValue("@customer", customer.Id);
                command.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                command.Parameters.AddWithValue("@subtotal", subtotal);
                command.Parameters.AddWithValue("@tax", tax);
                command.Parameters.AddWithValue("@discount", discount);
                command.Parameters.AddWithValue("@total", total);
                command.Parameters.AddWithValue("@payment", _payment.Text);
                saleId = Convert.ToInt64(command.ExecuteScalar());
            }

            foreach (CartLine line in _cart)
            {
                using (SqliteCommand stock = connection.CreateCommand())
                {
                    stock.Transaction = transaction;
                    stock.CommandText = "UPDATE Products SET StockLevel = StockLevel - @qty WHERE Id = @id AND StockLevel >= @qty";
                    stock.Parameters.AddWithValue("@qty", line.Quantity);
                    stock.Parameters.AddWithValue("@id", line.ProductId);
                    if (stock.ExecuteNonQuery() == 0)
                        throw new InvalidOperationException("Stock changed while processing " + line.ProductName + ".");
                }

                using (SqliteCommand item = connection.CreateCommand())
                {
                    item.Transaction = transaction;
                    item.CommandText = @"INSERT INTO SaleItems(SaleId, ProductId, ProductName, UnitPrice, Quantity, LineTotal)
                                         VALUES(@sale, @product, @name, @price, @qty, @total)";
                    item.Parameters.AddWithValue("@sale", saleId);
                    item.Parameters.AddWithValue("@product", line.ProductId);
                    item.Parameters.AddWithValue("@name", line.ProductName);
                    item.Parameters.AddWithValue("@price", line.UnitPrice);
                    item.Parameters.AddWithValue("@qty", line.Quantity);
                    item.Parameters.AddWithValue("@total", line.LineTotal);
                    item.ExecuteNonQuery();
                }

                using (SqliteCommand movement = connection.CreateCommand())
                {
                    movement.Transaction = transaction;
                    movement.CommandText = @"INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt)
                                             VALUES(@product, @change, 'Sale', @reference, @date)";
                    movement.Parameters.AddWithValue("@product", line.ProductId);
                    movement.Parameters.AddWithValue("@change", -line.Quantity);
                    movement.Parameters.AddWithValue("@reference", invoice);
                    movement.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    movement.ExecuteNonQuery();
                }
            }

            transaction.Commit();

            _cart.Clear();
            _discount.Value = 0;
            _invoiceLabel.Text = Database.NextDisplayInvoice();
            RefreshCart();
            LoadProducts();

            MessageBox.Show("Sale completed successfully.\nInvoice: " + invoice + "\nTotal: " + Theme.Money(total),
                "Transaction Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

            new ReceiptForm(invoice).ShowDialog(this);
        }
        catch (Exception exception)
        {
            transaction.Rollback();
            MessageBox.Show("The sale was rolled back and no data was saved.\n\n" + exception.Message,
                "Transaction Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void DemoSeedCart()
    {
        _cart.Clear();
        List<Product> products = Database.GetProducts().Where(p => p.StockLevel > 2).Take(3).ToList();
        foreach (Product product in products)
            _cart.Add(new CartLine { ProductId = product.Id, ProductName = product.Name, UnitPrice = product.Price, Quantity = 1 });
        if (_customer.Items.Count > 1) _customer.SelectedIndex = 1;
        _payment.SelectedIndex = 0;
        _discount.Value = 0;
        RefreshCart();
        Product sample = Database.GetProducts().FirstOrDefault();
        if (sample != null) _scanInput.Text = QrService.ItemPayload(sample);
        SetScanFeedback("Scanner ready - try From Image or press Enter", Theme.Muted);
    }
}
