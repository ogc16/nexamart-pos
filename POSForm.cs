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
    private readonly TextBox _scanInput = new TextBox
    {
        Font = Theme.TouchFont,
        PlaceholderText = "Scan QR / search name or SKU...  (Enter to add)"
    };
    private readonly FlowLayoutPanel _categoryStrip = new FlowLayoutPanel
    {
        Dock = DockStyle.Top,
        Height = 42,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        AutoScroll = true,
        BackColor = Color.White,
        Padding = new Padding(12, 5, 12, 5)
    };
    private readonly FlowLayoutPanel _quickStrip = new FlowLayoutPanel
    {
        Dock = DockStyle.Top,
        Height = 78,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        AutoScroll = true,
        BackColor = Theme.SurfaceTint,
        Padding = new Padding(12, 6, 12, 6)
    };
    private readonly Label _scanFeedback = new Label
    {
        Text = "Scanner ready",
        Font = new Font("Segoe UI", 9F, FontStyle.Bold),
        ForeColor = Theme.Muted,
        AutoSize = true
    };
    private readonly Label _cartStatus = new Label
    {
        Text = "Cart is empty",
        Font = Theme.TouchFont,
        ForeColor = Theme.Primary,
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
    private readonly Label _totalValue = new Label { Font = Theme.TotalFont, ForeColor = Theme.Success, AutoSize = true, Text = "KSh 0.00" };
    private bool _refreshing;
    private int _categoryFilter;
    private string _searchTerm = string.Empty;

    public POSForm()
    {
        Text = "Point of Sale - New Transaction";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        KeyPreview = true;
        BuildInterface();
        LoadCustomers();
        LoadCategories();
        LoadQuickItems();
        LoadProducts();
        RefreshCart();
        ActiveControl = _scanInput;
    }

    private static Label ValueLabel()
    {
        return new Label { Font = Theme.UiFont, ForeColor = Theme.Text, AutoSize = true, Text = "KSh 0.00" };
    }

    private void BuildInterface()
    {
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.F2)
            {
                e.Handled = true;
                CompleteSale(this, EventArgs.Empty);
            }
            else if (e.KeyCode == Keys.F3)
            {
                e.Handled = true;
                _scanInput.Focus();
                _scanInput.SelectAll();
            }
            else if (e.KeyCode == Keys.Delete && _cartGrid.Focused && !_cartGrid.IsCurrentCellInEditMode)
            {
                e.Handled = true;
                RemoveSelected();
            }
        };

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
        Label cashier = new Label { Text = "Cashier: Admin   |   " + DateTime.Now.ToString("dd MMM yyyy") + "   |   F3 scan   F2 pay", ForeColor = Color.FromArgb(205, 228, 245), Font = Theme.UiFont, Location = new Point(430, 38), AutoSize = true };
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
            SplitterDistance = 560,
            BackColor = Theme.Border
        };
        split.Panel1.BackColor = Color.White;
        split.Panel2.BackColor = Theme.Background;

        Panel findPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            BackColor = Theme.SurfaceTint,
            Padding = new Padding(14, 12, 14, 8)
        };
        _scanInput.Location = new Point(14, 10);
        _scanInput.Size = new Size(300, 36);
        _scanInput.KeyDown += (s, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.Handled = true;
            e.SuppressKeyPress = true;
            ProcessScan(_scanInput.Text);
        };
        _scanInput.TextChanged += (s, e) =>
        {
            _searchTerm = _scanInput.Text.Trim();
            if (!_searchTerm.StartsWith("NEXAMART:", StringComparison.OrdinalIgnoreCase))
                LoadProducts();
        };
        _scanFeedback.Location = new Point(14, 49);
        Button decodeImage = Theme.ActionButton("Scan Image", "search");
        decodeImage.Location = new Point(322, 11);
        decodeImage.Click += (s, e) => ScanFromImage();
        Button itemQr = Theme.ActionButton("Item QR", "product");
        itemQr.Location = new Point(450, 11);
        itemQr.Click += (s, e) => ShowItemQr();
        findPanel.Controls.AddRange(new Control[] { _scanInput, _scanFeedback, decodeImage, itemQr });
        split.Panel1.Controls.Add(findPanel);

        split.Panel1.Controls.Add(_categoryStrip);
        split.Panel1.Controls.Add(_quickStrip);

        _products.Dock = DockStyle.Fill;
        _products.BackColor = Color.White;
        _products.Font = new Font("Segoe UI", 10F);
        _products.Columns.Add("Product", 220);
        _products.Columns.Add("Price", 90, HorizontalAlignment.Right);
        _products.Columns.Add("Stock", 60, HorizontalAlignment.Right);
        _products.Columns.Add("Category", 150);
        _products.DoubleClick += (s, e) => AddSelectedProduct();
        split.Panel1.Controls.Add(_products);

        Button addButton = Theme.ActionButton("Add selected product to cart", "add", true);
        addButton.Dock = DockStyle.Bottom;
        addButton.Height = 48;
        addButton.Font = Theme.TouchFont;
        addButton.FlatAppearance.BorderSize = 0;
        addButton.Click += (s, e) => AddSelectedProduct();
        split.Panel1.Controls.Add(addButton);

        Panel cartBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = Theme.PrimarySoft,
            Padding = new Padding(14, 10, 14, 8)
        };
        Label cartTitle = new Label
        {
            Text = "CURRENT SALE",
            Font = Theme.TouchFont,
            ForeColor = Theme.Primary,
            Location = new Point(14, 11),
            AutoSize = true
        };
        _cartStatus.Location = new Point(170, 12);
        cartBanner.Controls.AddRange(new Control[] { cartTitle, _cartStatus });
        split.Panel2.Controls.Add(cartBanner);

        _cartGrid.Dock = DockStyle.Fill;
        Theme.StyleGrid(_cartGrid);
        _cartGrid.ReadOnly = false;
        _cartGrid.Font = new Font("Segoe UI", 10F);
        _cartGrid.RowTemplate.Height = 36;
        _cartGrid.ColumnHeadersHeight = 36;
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Product", Width = 190, ReadOnly = true });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Qty", Width = 50, ReadOnly = false });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Price", Width = 90, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", Width = 100, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });

        DataGridViewButtonColumn minus = new DataGridViewButtonColumn
        {
            HeaderText = "",
            Text = "-",
            UseColumnTextForButtonValue = true,
            Width = 38,
            FlatStyle = FlatStyle.Flat
        };
        minus.DefaultCellStyle.ForeColor = Theme.Danger;
        minus.DefaultCellStyle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        DataGridViewButtonColumn plus = new DataGridViewButtonColumn
        {
            HeaderText = "",
            Text = "+",
            UseColumnTextForButtonValue = true,
            Width = 38,
            FlatStyle = FlatStyle.Flat
        };
        plus.DefaultCellStyle.ForeColor = Theme.Success;
        plus.DefaultCellStyle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _cartGrid.Columns.Add(minus);
        _cartGrid.Columns.Add(plus);

        _cartGrid.CellValueChanged += CartCellChanged;
        _cartGrid.CellClick += CartCellClicked;
        split.Panel2.Controls.Add(_cartGrid);

        Panel totals = new Panel { Dock = DockStyle.Bottom, Height = 176, BackColor = Color.White, Padding = new Padding(16, 10, 16, 8) };
        AddTotalRow(totals, "Subtotal", _subtotalValue, 8);
        AddTotalRow(totals, "Discount", _discountValue, 32);
        AddTotalRow(totals, "VAT (16%)", _taxValue, 56);
        Label discountLabel = new Label { Text = "Discount (KSh)", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(250, 35), AutoSize = true };
        _discount.Location = new Point(340, 30);
        _discount.Size = new Size(100, 28);
        _discount.ValueChanged += (s, e) => RefreshCart();

        Panel totalCard = new Panel
        {
            Location = new Point(12, 88),
            Size = new Size(430, 74),
            BackColor = Theme.SuccessSoft
        };
        Label totalLabel = new Label
        {
            Text = "TOTAL TO PAY",
            Font = Theme.SmallFont,
            ForeColor = Theme.Success,
            Location = new Point(14, 8),
            AutoSize = true
        };
        _totalValue.Location = new Point(14, 28);
        totalCard.Controls.AddRange(new Control[] { totalLabel, _totalValue });

        totals.Controls.AddRange(new Control[] { discountLabel, _discount, totalCard });
        split.Panel2.Controls.Add(totals);

        Panel buttons = new Panel { Dock = DockStyle.Bottom, Height = 112, BackColor = Color.White, Padding = new Padding(14, 8, 14, 8) };
        Button remove = Theme.ActionButton("Remove", "delete");
        remove.Location = new Point(14, 8);
        remove.Click += (s, e) => RemoveSelected();
        Button clear = Theme.ActionButton("Clear", "restock");
        clear.Location = new Point(132, 8);
        clear.Click += (s, e) =>
        {
            _cart.Clear();
            RefreshCart();
            SetScanFeedback("Cart cleared", Theme.Muted);
        };
        Button complete = Theme.PayButton("COMPLETE SALE  (F2)");
        complete.Location = new Point(14, 48);
        complete.Size = new Size(430, 56);
        complete.AutoSize = false;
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

    private void LoadCategories()
    {
        _categoryStrip.Controls.Clear();
        Button all = Theme.ChipButton("All items", _categoryFilter == 0);
        all.Click += (s, e) => SelectCategory(0);
        _categoryStrip.Controls.Add(all);
        foreach (Category category in Database.GetCategories())
        {
            Button chip = Theme.ChipButton(category.Name, _categoryFilter == category.Id);
            int id = category.Id;
            chip.Click += (s, e) => SelectCategory(id);
            _categoryStrip.Controls.Add(chip);
        }
    }

    private void SelectCategory(int categoryId)
    {
        _categoryFilter = categoryId;
        LoadCategories();
        LoadProducts();
    }

    private void LoadQuickItems()
    {
        _quickStrip.Controls.Clear();
        foreach (Product product in Database.GetQuickItems())
        {
            Button tile = Theme.TileButton(Truncate(product.Name, 18), Theme.Money(product.Price));
            tile.Enabled = product.StockLevel > 0;
            tile.Tag = product;
            tile.Click += (s, e) => AddProductToCart((Product)((Button)s).Tag);
            _quickStrip.Controls.Add(tile);
        }
    }

    private static string Truncate(string value, int length)
    {
        return value.Length <= length ? value : value.Substring(0, length - 1) + ".";
    }

    private void LoadProducts()
    {
        _products.Items.Clear();
        foreach (Product product in Database.GetProducts(_searchTerm, _categoryFilter))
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
        string raw = payload.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            SetScanFeedback("Scan was empty.", Theme.Danger);
            return;
        }

        string sku = QrService.SkuFromPayload(raw);
        Product product = string.IsNullOrWhiteSpace(sku) ? null : Database.GetProductBySku(sku);

        if (product == null)
        {
            string term = raw.StartsWith("NEXAMART:", StringComparison.OrdinalIgnoreCase) ? sku : raw;
            List<Product> matches = Database.GetProducts(term, 0);
            if (matches.Count == 1)
            {
                product = matches[0];
            }
            else if (matches.Count > 1)
            {
                _categoryFilter = 0;
                _scanInput.Clear();
                _searchTerm = term;
                LoadCategories();
                LoadProducts();
                SetScanFeedback(matches.Count + " matches shown - choose one below.", Theme.Primary);
                return;
            }
        }

        if (product == null)
        {
            SetScanFeedback("No product found for " + raw + ".", Theme.Danger);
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

    private void CartCellClicked(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _cart.Count) return;
        if (e.ColumnIndex == 4) ChangeQuantity(e.RowIndex, -1);
        else if (e.ColumnIndex == 5) ChangeQuantity(e.RowIndex, 1);
    }

    private void ChangeQuantity(int row, int delta)
    {
        CartLine line = _cart[row];
        int next = line.Quantity + delta;
        if (next < 1)
        {
            _cart.RemoveAt(row);
            SetScanFeedback("Removed " + line.ProductName, Theme.Muted);
        }
        else
        {
            Product product = Database.GetProducts().FirstOrDefault(p => p.Id == line.ProductId);
            if (product != null && next > product.StockLevel)
            {
                SetScanFeedback("Only " + product.StockLevel + " left in stock", Theme.Danger);
                return;
            }
            line.Quantity = next;
            SetScanFeedback(line.ProductName + " x" + next, Theme.Primary);
        }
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

        int units = _cart.Sum(line => line.Quantity);
        _cartStatus.Text = units == 0 ? "Cart is empty" : units + " item(s) in cart";
        _cartStatus.ForeColor = units == 0 ? Theme.Muted : Theme.Primary;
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
            LoadQuickItems();
            SetScanFeedback("Sale saved - ready for the next customer", Theme.Success);
            _scanInput.Focus();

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
