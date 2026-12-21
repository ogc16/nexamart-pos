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
        PlaceholderText = LocaleService.T("pos.scan_placeholder", "Scan QR / search name or SKU...  (Enter to add)")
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
        Text = LocaleService.T("pos.scanner_ready", "Scanner ready"),
        Font = Theme.Sans(9F, FontStyle.Bold),
        ForeColor = Theme.Muted,
        AutoSize = true
    };
    private readonly Label _cartStatus = new Label
    {
        Text = LocaleService.T("pos.cart_empty", "Cart is empty"),
        Font = Theme.TouchFont,
        ForeColor = Theme.Primary,
        AutoSize = true
    };
    private readonly DataGridView _cartGrid = new DataGridView();
    private readonly ComboBox _customer = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont };
    private readonly NumericUpDown _discount = new NumericUpDown { Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Font = Theme.UiFont };
    private readonly NumericUpDown _redeemPoints = new NumericUpDown { Minimum = 0, Maximum = 1000000, DecimalPlaces = 0, Font = Theme.UiFont, Width = 100 };
    private readonly Label _pointsAvail = new Label { Text = LocaleService.T("pos.points_zero", "Points: 0"), Font = Theme.SmallFont, ForeColor = Theme.Muted, AutoSize = true };
    private readonly Label _invoiceLabel = new Label { ForeColor = Color.White, Font = Theme.Sans(13F, FontStyle.Bold), AutoSize = true };
    private readonly Label _subtotalValue = ValueLabel();
    private readonly Label _discountValue = ValueLabel();
    private readonly Label _taxValue = ValueLabel();
    private readonly Label _depositValue = ValueLabel();
    private readonly Label _totalValue = new Label { Font = Theme.TotalFont, ForeColor = Theme.Success, AutoSize = true, Text = "KSh 0.00" };
    private bool _refreshing;
    private int _categoryFilter;
    private string _searchTerm = string.Empty;

    public POSForm()
    {
        Text = LocaleService.T("pos.form_title", "Point of Sale - New Transaction");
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
            else if (e.KeyCode == Keys.F4)
            {
                e.Handled = true;
                CompleteSaleWith("Cash", true);
            }
        };

        Panel header = new Panel { Dock = DockStyle.Top, Height = 76, Padding = new Padding(20, 10, 20, 10) };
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

        TableLayoutPanel headerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        headerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        Label invoiceCaption = new Label
        {
            Text = LocaleService.T("pos.invoice", "INVOICE"),
            ForeColor = Color.FromArgb(190, 218, 238),
            Font = Theme.SmallFont,
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 0),
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom
        };
        _invoiceLabel.AutoSize = true;
        _invoiceLabel.Margin = new Padding(0, 2, 12, 0);
        _invoiceLabel.Anchor = AnchorStyles.Left | AnchorStyles.Top;

        Label cashier = new Label
        {
            Text = LocaleService.T("pos.cashier_prefix", "Cashier: ") + AppSession.CashierName + "   |   " + LocaleService.FormatDate(DateTime.Now) + "   |   " + LocaleService.T("pos.scan_pay_shortcuts", "F3 scan   F2 pay"),
            ForeColor = Color.FromArgb(205, 228, 245),
            Font = Theme.UiFont,
            AutoSize = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Margin = new Padding(8, 0, 0, 0)
        };

        headerLayout.Controls.Add(invoiceCaption, 0, 0);
        headerLayout.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent }, 1, 0);
        headerLayout.Controls.Add(_invoiceLabel, 0, 1);
        headerLayout.Controls.Add(cashier, 1, 1);
        header.Controls.Add(headerLayout);
        Controls.Add(header);

        Panel meta = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.White, Padding = new Padding(18, 10, 18, 10) };
        TableLayoutPanel metaLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 1,
            Margin = Padding.Empty
        };
        metaLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        metaLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F));
        metaLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        metaLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        Label customerLabel = new Label
        {
            Text = LocaleService.T("pos.customer", "Customer"),
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 8, 8, 0)
        };
        _customer.Dock = DockStyle.Fill;
        _customer.Margin = new Padding(0, 2, 12, 0);
        _customer.MinimumSize = new Size(180, 0);

        Label vat = new Label
        {
            Text = LocaleService.TaxLabel + LocaleService.T("pos.applied_to_taxable_amount", " applied to taxable amount"),
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(8, 8, 0, 0)
        };

        metaLayout.Controls.Add(customerLabel, 0, 0);
        metaLayout.Controls.Add(_customer, 1, 0);
        metaLayout.Controls.Add(vat, 2, 0);
        meta.Controls.Add(metaLayout);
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
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Theme.SurfaceTint,
            Padding = new Padding(14, 10, 14, 8)
        };
        TableLayoutPanel findLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 2,
            Margin = Padding.Empty
        };
        findLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        findLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        findLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        findLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        findLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _scanInput.Dock = DockStyle.Fill;
        _scanInput.Margin = new Padding(0, 2, 8, 2);
        _scanInput.MinimumSize = new Size(180, 0);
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

        Button decodeImage = Theme.ActionButton(LocaleService.T("pos.scan_image", "Scan Image"), "search");
        decodeImage.AutoSize = true;
        decodeImage.Margin = new Padding(0, 2, 8, 2);
        decodeImage.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        decodeImage.Click += (s, e) => ScanFromImage();

        Button itemQr = Theme.ActionButton(LocaleService.T("pos.item_qr", "Item QR"), "product");
        itemQr.AutoSize = true;
        itemQr.Margin = new Padding(0, 2, 0, 2);
        itemQr.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        itemQr.Click += (s, e) => ShowItemQr();

        _scanFeedback.AutoSize = true;
        _scanFeedback.Margin = new Padding(2, 2, 0, 0);
        _scanFeedback.Dock = DockStyle.Fill;

        findLayout.Controls.Add(_scanInput, 0, 0);
        findLayout.Controls.Add(decodeImage, 1, 0);
        findLayout.Controls.Add(itemQr, 2, 0);
        findLayout.Controls.Add(_scanFeedback, 0, 1);
        findLayout.SetColumnSpan(_scanFeedback, 3);
        findPanel.Controls.Add(findLayout);
        split.Panel1.Controls.Add(findPanel);

        split.Panel1.Controls.Add(_categoryStrip);
        split.Panel1.Controls.Add(_quickStrip);

        _products.Dock = DockStyle.Fill;
        _products.BackColor = Color.White;
        _products.Font = Theme.Sans(10F);
        _products.Columns.Add(LocaleService.T("pos.product", "Product"), 220);
        _products.Columns.Add(LocaleService.T("pos.price", "Price"), 90, HorizontalAlignment.Right);
        _products.Columns.Add(LocaleService.T("pos.stock", "Stock"), 60, HorizontalAlignment.Right);
        _products.Columns.Add(LocaleService.T("pos.category", "Category"), 150);
        // Single click on a product row adds it straight to the cart for checkout.
        _products.Click += (s, e) => AddSelectedProduct();
        split.Panel1.Controls.Add(_products);

        Button addButton = Theme.ActionButton(LocaleService.T("pos.add_selected_to_cart", "Add selected product to cart"), "add", true);
        addButton.Dock = DockStyle.Bottom;
        addButton.Height = 48;
        addButton.Font = Theme.TouchFont;
        addButton.FlatAppearance.BorderSize = 0;
        addButton.Click += (s, e) => AddSelectedProduct();
        split.Panel1.Controls.Add(addButton);

        Panel cartBanner = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Theme.PrimarySoft,
            Padding = new Padding(14, 10, 14, 8)
        };
        TableLayoutPanel cartBannerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty
        };
        cartBannerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        cartBannerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        cartBannerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        Label cartTitle = new Label
        {
            Text = LocaleService.T("pos.current_sale", "CURRENT SALE"),
            Font = Theme.TouchFont,
            ForeColor = Theme.Primary,
            AutoSize = true,
            Margin = new Padding(0, 2, 8, 0),
            Anchor = AnchorStyles.Left
        };
        _cartStatus.AutoSize = true;
        _cartStatus.Margin = new Padding(0, 3, 0, 0);
        _cartStatus.Anchor = AnchorStyles.Left;

        cartBannerLayout.Controls.Add(cartTitle, 0, 0);
        cartBannerLayout.Controls.Add(_cartStatus, 1, 0);
        cartBanner.Controls.Add(cartBannerLayout);
        split.Panel2.Controls.Add(cartBanner);

        _cartGrid.Dock = DockStyle.Fill;
        Theme.StyleGrid(_cartGrid);
        _cartGrid.ReadOnly = false;
        _cartGrid.Font = Theme.Sans(10F);
        _cartGrid.RowTemplate.Height = 36;
        _cartGrid.ColumnHeadersHeight = 36;
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("pos.product", "Product"), Width = 190, ReadOnly = true });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("pos.qty", "Qty"), Width = 50, ReadOnly = false });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("pos.price", "Price"), Width = 90, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("pos.total", "Total"), Width = 100, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });

        DataGridViewButtonColumn minus = new DataGridViewButtonColumn
        {
            HeaderText = "",
            Text = "-",
            UseColumnTextForButtonValue = true,
            Width = 38,
            FlatStyle = FlatStyle.Flat
        };
        minus.DefaultCellStyle.ForeColor = Theme.Danger;
        minus.DefaultCellStyle.Font = Theme.Sans(12F, FontStyle.Bold);
        DataGridViewButtonColumn plus = new DataGridViewButtonColumn
        {
            HeaderText = "",
            Text = "+",
            UseColumnTextForButtonValue = true,
            Width = 38,
            FlatStyle = FlatStyle.Flat
        };
        plus.DefaultCellStyle.ForeColor = Theme.Success;
        plus.DefaultCellStyle.Font = Theme.Sans(12F, FontStyle.Bold);
        _cartGrid.Columns.Add(minus);
        _cartGrid.Columns.Add(plus);

        _cartGrid.CellValueChanged += CartCellChanged;
        _cartGrid.CellClick += CartCellClicked;
        split.Panel2.Controls.Add(_cartGrid);

        Panel totals = new Panel { Dock = DockStyle.Bottom, Height = 210, BackColor = Color.White, Padding = new Padding(16, 10, 16, 8) };
        AddTotalRow(totals, LocaleService.T("pos.subtotal", "Subtotal"), _subtotalValue, 6);
        AddTotalRow(totals, LocaleService.T("pos.discount", "Discount"), _discountValue, 26);
        AddTotalRow(totals, LocaleService.T("pos.tax", "Tax"), _taxValue, 46);
        AddTotalRow(totals, LocaleService.T("pos.deposit", "Deposit"), _depositValue, 66);
        Label discountLabel = new Label { Text = LocaleService.T("pos.discount_ksh", "Discount (KSh)"), Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(250, 24), AutoSize = true };
        _discount.Location = new Point(340, 20);
        _discount.Size = new Size(100, 28);
        _discount.ValueChanged += (s, e) => RefreshCart();
        Label redeemLabel = new Label { Text = LocaleService.T("pos.redeem_pts", "Redeem Pts"), Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(250, 54), AutoSize = true };
        _redeemPoints.Location = new Point(340, 50); _redeemPoints.Size = new Size(100, 28);
        _redeemPoints.ValueChanged += (s, e) => RefreshCart();
        _pointsAvail.Location = new Point(250, 76);

        Panel totalCard = new Panel
        {
            Location = new Point(12, 118),
            Size = new Size(430, 74),
            BackColor = Theme.SuccessSoft
        };
        Label totalLabel = new Label
        {
            Text = LocaleService.T("pos.total_to_pay", "TOTAL TO PAY"),
            Font = Theme.SmallFont,
            ForeColor = Theme.Success,
            Location = new Point(14, 8),
            AutoSize = true
        };
        _totalValue.Location = new Point(14, 28);
        totalCard.Controls.AddRange(new Control[] { totalLabel, _totalValue });

        totals.Controls.AddRange(new Control[] { discountLabel, _discount, redeemLabel, _redeemPoints, _pointsAvail, totalCard });
        split.Panel2.Controls.Add(totals);

        Panel buttons = new Panel { Dock = DockStyle.Bottom, Height = 188, BackColor = Color.White, Padding = new Padding(14, 8, 14, 8) };
        Button hold = Theme.ActionButton(LocaleService.T("pos.hold_sale", "Hold Sale"), "save"); hold.Location = new Point(14, 8); hold.Click += (s, e) => HoldCurrentSale();
        Button held = Theme.ActionButton(LocaleService.T("pos.held_sales", "Held Sales"), "restock"); held.Location = new Point(154, 8); held.Click += (s, e) => OpenHeldSales();
        Button clear = Theme.ActionButton(LocaleService.T("pos.clear", "Clear"), "restock"); clear.Location = new Point(294, 8); clear.Click += (s, e) => { _cart.Clear(); RefreshCart(); SetScanFeedback(LocaleService.T("pos.cart_cleared", "Cart cleared"), Theme.Muted); };
        Button remove = Theme.ActionButton(LocaleService.T("pos.remove", "Remove"), "delete"); remove.Location = new Point(434, 8); remove.Click += (s, e) => RemoveSelected();

        Button cash = Theme.ActionButton(LocaleService.T("pos.cash_f4", "Cash (F4)"), "sale"); cash.Location = new Point(14, 52); cash.Size = new Size(100, 36); cash.AutoSize = false; cash.Click += (s, e) => CompleteSaleWith("Cash", true);
        Button card = Theme.ActionButton(LocaleService.T("pos.card", "Card"), "sale"); card.Location = new Point(120, 52); card.Size = new Size(90, 36); card.AutoSize = false; card.Click += (s, e) => CompleteSaleWith("Card", false);
        Button mobile = Theme.ActionButton(LocaleService.T("pos.mobile", "Mobile"), "sale"); mobile.Location = new Point(216, 52); mobile.Size = new Size(90, 36); mobile.AutoSize = false; mobile.Click += (s, e) => CompleteSaleWith("Mobile Money", false);
        Button ebt = Theme.ActionButton(LocaleService.T("pos.ebt_snap", "EBT/SNAP"), "sale"); ebt.Location = new Point(312, 52); ebt.Size = new Size(100, 36); ebt.AutoSize = false; ebt.Click += (s, e) => CompleteSaleWith("EBT/SNAP", false);

        Button complete = Theme.PayButton(LocaleService.T("pos.complete_sale_f2", "COMPLETE SALE  (F2)"));
        complete.Location = new Point(14, 96);
        complete.Size = new Size(520, 56);
        complete.AutoSize = false;
        complete.Click += CompleteSale;
        buttons.Controls.AddRange(new Control[] { hold, held, clear, remove, cash, card, mobile, ebt, complete });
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
        _customer.SelectedIndexChanged -= CustomerChanged;
        _customer.SelectedIndexChanged += CustomerChanged;
        if (_customer.Items.Count > 0) _customer.SelectedIndex = 0;
        UpdateLoyaltyPoints();
    }

    private void CustomerChanged(object sender, EventArgs e) { UpdateLoyaltyPoints(); RefreshCart(); }

    private void UpdateLoyaltyPoints()
    {
        try
        {
            int points = 0;
            if (_customer.SelectedItem is Customer c)
            {
                object val = Database.Scalar("SELECT Points FROM LoyaltyCards WHERE CustomerId=@id LIMIT 1", cmd => cmd.Parameters.AddWithValue("@id", c.Id));
                points = val == null || val == DBNull.Value ? 0 : Convert.ToInt32(val);
            }
            _pointsAvail.Text = LocaleService.T("pos.points_prefix", "Points: ") + points + LocaleService.T("pos.points_value_prefix", " (value ") + LocaleService.Money(points * (LocaleService.LoyaltyPointValue > 0 ? LocaleService.LoyaltyPointValue : 1m)) + ")";
            _redeemPoints.Maximum = Math.Max(0, points);
            if (_redeemPoints.Value > points) _redeemPoints.Value = points;
        }
        catch { _pointsAvail.Text = LocaleService.T("pos.points_zero", "Points: 0"); }
    }

    private void LoadCategories()
    {
        _categoryStrip.Controls.Clear();
        Button all = Theme.ChipButton(LocaleService.T("pos.all_items", "All items"), _categoryFilter == 0);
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
                item.SubItems[2].Text = LocaleService.T("pos.out", "OUT");
            }
            _products.Items.Add(item);
        }
    }

    private void AddSelectedProduct()
    {
        if (_products.SelectedItems.Count == 0)
        {
            MessageBox.Show(LocaleService.T("pos.choose_product_first", "Choose a product from the list first."), LocaleService.T("pos.point_of_sale", "Point of Sale"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        AddProductToCart((Product)_products.SelectedItems[0].Tag);
    }

    private void AddProductToCart(Product product)
    {
        if (product == null)
        {
            SetScanFeedback(LocaleService.T("pos.unknown_product", "Unknown product."), Theme.Danger);
            return;
        }
        if (product.StockLevel <= 0)
        {
            MessageBox.Show(product.Name + LocaleService.T("pos.is_out_of_stock", " is out of stock."), LocaleService.T("pos.point_of_sale", "Point of Sale"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetScanFeedback(product.Name + LocaleService.T("pos.is_out_of_stock", " is out of stock."), Theme.Danger);
            return;
        }

        CartLine line = _cart.FirstOrDefault(item => item.ProductId == product.Id);
        if (line == null)
        {
            _cart.Add(new CartLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = 1,
                TaxCategoryId = product.TaxCategoryId,
                IsAgeRestricted = product.IsAgeRestricted,
                MinAge = product.MinAge,
                IsSnapEligible = product.IsSnapEligible,
                UnitDeposit = product.DepositAmount,
                Deposit = product.DepositAmount,
                CostAtSale = product.Cost
            });
        }
        else if (line.Quantity < product.StockLevel)
        {
            line.Quantity++;
        }
        else
        {
            MessageBox.Show(LocaleService.T("pos.no_more_stock_for_prefix", "No more stock available for ") + product.Name + ".", LocaleService.T("pos.point_of_sale", "Point of Sale"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetScanFeedback(LocaleService.T("pos.stock_limit_reached_for_prefix", "Stock limit reached for ") + product.Name + ".", Theme.Danger);
            return;
        }
        RefreshCart();
        SetScanFeedback(LocaleService.T("pos.added_prefix", "Added ") + product.Name, Theme.Success);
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
            SetScanFeedback(LocaleService.T("pos.scan_empty", "Scan was empty."), Theme.Danger);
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
                SetScanFeedback(matches.Count + LocaleService.T("pos.matches_shown_choose_below", " matches shown - choose one below."), Theme.Primary);
                return;
            }
        }

        if (product == null)
        {
            SetScanFeedback(LocaleService.T("pos.no_product_found_for_prefix", "No product found for ") + raw + ".", Theme.Danger);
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
            Title = LocaleService.T("pos.open_qr_image_title", "Open QR code image"),
            Filter = LocaleService.T("pos.qr_image_filter", "QR image") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            using Bitmap image = new Bitmap(dialog.FileName);
            string payload = QrService.Decode(image);
            if (string.IsNullOrWhiteSpace(payload))
            {
                SetScanFeedback(LocaleService.T("pos.no_qr_in_image", "No QR code found in that image."), Theme.Danger);
                return;
            }
            ProcessScan(payload);
        }
        catch (Exception exception)
        {
            MessageBox.Show(LocaleService.T("pos.could_not_read_image", "Could not read that image.\n\n") + exception.Message,
                LocaleService.T("pos.qr_decode_failed", "QR Decode Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowItemQr()
    {
        if (_products.SelectedItems.Count == 0)
        {
            MessageBox.Show(LocaleService.T("pos.choose_product_for_qr", "Choose a product first to generate its QR label."),
                LocaleService.T("pos.item_qr", "Item QR"), MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            MessageBox.Show(LocaleService.T("pos.quantity_must_be_whole", "Quantity must be a whole number of at least 1."), LocaleService.T("pos.invalid_quantity", "Invalid quantity"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshCart();
            return;
        }

        Product product = Database.GetProducts().FirstOrDefault(p => p.Id == _cart[e.RowIndex].ProductId);
        if (product != null && quantity > product.StockLevel)
        {
            MessageBox.Show(LocaleService.T("pos.only_prefix", "Only ") + product.StockLevel + LocaleService.T("pos.units_of", " unit(s) of ") + product.Name + LocaleService.T("pos.remain_suffix", " remain."), LocaleService.T("pos.insufficient_stock", "Insufficient stock"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            SetScanFeedback(LocaleService.T("pos.removed_prefix", "Removed ") + line.ProductName, Theme.Muted);
        }
        else
        {
            Product product = Database.GetProducts().FirstOrDefault(p => p.Id == line.ProductId);
            if (product != null && next > product.StockLevel)
            {
                SetScanFeedback(LocaleService.T("pos.only_prefix", "Only ") + product.StockLevel + LocaleService.T("pos.left_in_stock", " left in stock"), Theme.Danger);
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
        decimal loyaltyDiscount = Math.Max(0m, (decimal)_redeemPoints.Value) * (LocaleService.LoyaltyPointValue > 0 ? LocaleService.LoyaltyPointValue : 1m); SaleTotals totals = PosSaleService.Calculate(_cart, discount, loyaltyDiscount);

        _subtotalValue.Text = Theme.Money(totals.SubTotal);
        _discountValue.Text = Theme.Money(totals.Discount);
        _taxValue.Text = Theme.Money(totals.Tax);
        _depositValue.Text = Theme.Money(totals.Deposit);
        _totalValue.Text = Theme.Money(totals.Total);

        int units = _cart.Sum(line => line.Quantity);
        _cartStatus.Text = units == 0 ? LocaleService.T("pos.cart_empty", "Cart is empty") : units + LocaleService.T("pos.items_in_cart", " item(s) in cart");
        _cartStatus.ForeColor = units == 0 ? Theme.Muted : Theme.Primary;
    }

    private void CompleteSale(object sender, EventArgs e) => CompleteSaleWith(null, false);

    private void CompleteSaleWith(string preselectMethod, bool exactAmount)
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show(LocaleService.T("pos.add_at_least_one_item", "Add at least one item to the cart."), LocaleService.T("pos.point_of_sale", "Point of Sale"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_customer.SelectedItem == null)
        {
            MessageBox.Show(LocaleService.T("pos.choose_customer", "Choose a customer."), LocaleService.T("pos.point_of_sale", "Point of Sale"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Customer customer = (Customer)_customer.SelectedItem;
        decimal subtotal = _cart.Sum(line => line.LineTotal);
        decimal discount = Math.Min(_discount.Value, subtotal);
        decimal loyaltyDiscount = Math.Max(0m, (decimal)_redeemPoints.Value) * (LocaleService.LoyaltyPointValue > 0 ? LocaleService.LoyaltyPointValue : 1m); SaleTotals totals = PosSaleService.Calculate(_cart, discount, loyaltyDiscount);

        string cashier = AppSession.CashierName;

        try
        {
            bool ageVerified = false;
            CartLine restricted = _cart.FirstOrDefault(l => l.IsAgeRestricted || l.MinAge > 0);
            if (restricted != null)
            {
                int minAge = restricted.MinAge > 0 ? restricted.MinAge : 21;
                DialogResult verify = MessageBox.Show(
                    LocaleService.T("pos.age_verification_required_for", "Age verification required for: ") + restricted.ProductName + LocaleService.T("pos.minimum_age_prefix", "\nMinimum age: ") + minAge + LocaleService.T("pos.age_verified_confirm_suffix", "+\n\nHas the customer's age been verified?"),
                    LocaleService.T("pos.age_verification", "Age Verification"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (verify != DialogResult.Yes) return;
                ageVerified = true;
                AuditService.Log("AgeVerification", restricted.ProductId.ToString(), "Verified", cashier, "Checkout age check", afterJson: $"{{\"minAge\":{minAge}}}");
            }

            Shift shift = ShiftService.GetOpenShift(1);
            int shiftId = shift?.Id ?? 0;

            using PaymentForm payment = new PaymentForm(totals.Total, cashier, false, preselectMethod, exactAmount) { Owner = this };
            if (payment.ShowDialog() != DialogResult.OK) return;

            SaleCompletion completion = PosSaleService.CompleteSale(
                customer.Id,
                cashier,
                _cart,
                discount,
                payment.Payments,
                AppSession.IsAdmin,
                "Cashier requested admin override for stock shortage",
                1,
                shiftId,
                ageVerified);
            _cart.Clear();
            _discount.Value = 0;
            _invoiceLabel.Text = Database.NextDisplayInvoice();
            RefreshCart();
            LoadProducts();
            LoadQuickItems();
            SetScanFeedback(LocaleService.T("pos.sale_saved_ready", "Sale saved - ready for the next customer"), Theme.Success);
            _scanInput.Focus();

            MessageBox.Show(LocaleService.T("pos.sale_completed_success", "Sale completed successfully.\nInvoice: ") + completion.InvoiceNo + LocaleService.T("pos.total_prefix", "\nTotal: ") + Theme.Money(completion.Total) + LocaleService.T("pos.change_due_prefix", "\nChange due: ") + Theme.Money(completion.ChangeDue) + LocaleService.T("pos.loyalty_points_earned_prefix", "\nLoyalty points earned: ") + completion.PointsEarned,
                LocaleService.T("pos.transaction_saved", "Transaction Saved"), MessageBoxButtons.OK, MessageBoxIcon.Information);

            new ReceiptForm(completion.InvoiceNo).ShowDialog(this);
        }
        catch (Exception exception)
        {
            Program.LogException(exception);
            MessageBox.Show(LocaleService.T("pos.sale_not_completed", "The sale could not be completed and no further action was taken.\n\n") + exception.ToString(),
                LocaleService.T("pos.transaction_failed", "Transaction Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void DemoSeedCart()
    {
        _cart.Clear();
        List<Product> products = Database.GetProducts().Where(p => p.StockLevel > 2).Take(3).ToList();
        foreach (Product product in products)
            _cart.Add(new CartLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = 1,
                TaxCategoryId = product.TaxCategoryId,
                IsAgeRestricted = product.IsAgeRestricted,
                MinAge = product.MinAge,
                IsSnapEligible = product.IsSnapEligible,
                UnitDeposit = product.DepositAmount,
                Deposit = product.DepositAmount,
                CostAtSale = product.Cost
            });
        if (_customer.Items.Count > 1) _customer.SelectedIndex = 1;
        RefreshCart();
        Product sample = Database.GetProducts().FirstOrDefault();
        if (sample != null) _scanInput.Text = QrService.ItemPayload(sample);
        SetScanFeedback(LocaleService.T("pos.scanner_ready_try_image", "Scanner ready - try From Image or press Enter"), Theme.Muted);
    }

    private void HoldCurrentSale()
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show(LocaleService.T("pos.add_item_before_hold", "Add at least one item to the cart before holding a sale."), LocaleService.T("pos.hold_sale", "Hold Sale"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Customer customer = _customer.SelectedItem as Customer;
        int customerId = customer != null ? customer.Id : 1;
        decimal subtotal = _cart.Sum(line => line.LineTotal);
        decimal discount = Math.Min(_discount.Value, subtotal);
        HeldSaleSummary held = HeldSaleService.Hold(customerId, AppSession.CashierName, _cart, discount, "Held at the counter");

        _cart.Clear();
        _discount.Value = 0;
        RefreshCart();
        SetScanFeedback(LocaleService.T("pos.sale_held_prefix", "Sale held - ") + held.Reference, Theme.Success);
    }

    private void OpenHeldSales()
    {
        HeldSalesForm form = new HeldSalesForm();
        form.OnResume += ResumeHeldSale;
        form.ShowDialog(this);
    }

    private void ResumeHeldSale(HeldSaleResume resume)
    {
        foreach (CartLine line in resume.Lines)
        {
            if (line == null || line.Quantity <= 0) continue;

            CartLine existing = _cart.FirstOrDefault(item => item.ProductId == line.ProductId);
            if (existing == null)
            {
                Product product = Database.GetProducts().FirstOrDefault(p => p.Id == line.ProductId);
                _cart.Add(new CartLine
                {
                    ProductId = line.ProductId,
                    ProductName = line.ProductName,
                    UnitPrice = line.UnitPrice,
                    Quantity = line.Quantity,
                    TaxCategoryId = product?.TaxCategoryId ?? 1,
                    IsAgeRestricted = product?.IsAgeRestricted ?? false,
                    MinAge = product?.MinAge ?? 0,
                    IsSnapEligible = product?.IsSnapEligible ?? true,
                    UnitDeposit = product?.DepositAmount ?? 0m,
                    Deposit = (product?.DepositAmount ?? 0m) * line.Quantity,
                    CostAtSale = product?.Cost ?? 0m
                });
            }
            else
            {
                Product product = Database.GetProducts().FirstOrDefault(p => p.Id == line.ProductId);
                int next = existing.Quantity + line.Quantity;
                if (product != null && next > product.StockLevel) next = product.StockLevel;
                if (next < 1) continue;
                existing.Quantity = next;
            }
        }

        RefreshCart();
        SetScanFeedback(LocaleService.T("pos.held_sale_resumed_prefix", "Held sale resumed - ") + resume.Reference, Theme.Success);
    }
}
