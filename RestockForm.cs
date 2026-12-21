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
    private readonly ComboBox _products = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 320 };
    private readonly ComboBox _adjustProducts = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 320 };
    private readonly TextBox _supplier = new TextBox { Font = Theme.UiFont, Width = 320 };
    private readonly NumericUpDown _quantity = new NumericUpDown { Minimum = 1, Maximum = 10000, Value = 1, Font = Theme.UiFont, Width = 140 };
    private readonly NumericUpDown _cost = new NumericUpDown { Minimum = 0, Maximum = 1000000, DecimalPlaces = 2, Font = Theme.UiFont, Width = 140 };
    private readonly TextBox _note = new TextBox { Font = Theme.UiFont, Width = 320 };
    private readonly NumericUpDown _adjustQuantity = new NumericUpDown { Minimum = -10000, Maximum = 10000, Value = -1, Font = Theme.UiFont, Width = 140 };
    private readonly ComboBox _reason = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 320 };
    private readonly TextBox _adjustNote = new TextBox { Font = Theme.UiFont, Width = 320 };
    private readonly DataGridView _movements = new DataGridView();
    private readonly Label _footer = new Label { Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };

    private readonly Label _receiveStockInfo = new Label { AutoSize = true, Font = Theme.SmallFont, ForeColor = Theme.Muted, Margin = new Padding(0, 6, 0, 0) };
    private readonly Label _adjustStockInfo = new Label { AutoSize = true, Font = Theme.SmallFont, ForeColor = Theme.Muted, Margin = new Padding(0, 6, 0, 0) };
    private readonly Label _statReceived = MakeStat("0", "Received today");
    private readonly Label _statSold = MakeStat("0", "Sold today");
    private readonly Label _statMovements = MakeStat("0", "Movements shown");

    private List<Product> _productList = new List<Product>();

    public RestockForm() : this(0) { }
    public RestockForm(int productId)
    {
        Text = LocaleService.T("restock.receiveStock", "Receive Stock");
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        LoadProducts(productId);
        LoadMovements();
    }

    private void BuildInterface()
    {
        AutoScroll = true;

        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = new Padding(0)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildStats(), 0, 0);
        root.Controls.Add(BuildActionArea(), 0, 1);
        root.Controls.Add(BuildMovementsArea(), 0, 2);
        Controls.Add(root);
    }

    private Control BuildStats()
    {
        TableLayoutPanel panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Theme.Background,
            Padding = new Padding(16, 12, 16, 0),
            Margin = Padding.Empty
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(StatCard(_statReceived, Theme.Success), 0, 0);
        panel.Controls.Add(StatCard(_statSold, Theme.Warning), 1, 0);
        panel.Controls.Add(StatCard(_statMovements, Theme.Primary), 2, 0);
        return panel;
    }

    private static Label MakeStat(string value, string caption)
    {
        return new Label { Text = value, Font = Theme.Sans(16F, FontStyle.Bold), ForeColor = Theme.Ink, Tag = caption, AutoSize = true };
    }

    private static Panel StatCard(Label valueLabel, Color accent)
    {
        Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12, 8, 12, 8), MinimumSize = new Size(0, 72) };
        Panel bar = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent };
        Label caption = new Label { Text = valueLabel.Tag?.ToString() ?? "", Font = Theme.SmallFont, ForeColor = Theme.Muted, Dock = DockStyle.Bottom, Height = 18, TextAlign = ContentAlignment.MiddleLeft };
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.TextAlign = ContentAlignment.MiddleLeft;
        valueLabel.AutoSize = false;
        card.Controls.Add(valueLabel);
        card.Controls.Add(caption);
        card.Controls.Add(bar);
        return card;
    }

    private Control BuildActionArea()
    {
        TableLayoutPanel panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background,
            Padding = new Padding(16, 0, 16, 8),
            Margin = Padding.Empty
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        panel.Controls.Add(BuildReceiveCard(), 0, 0);
        panel.Controls.Add(BuildAdjustCard(), 1, 0);
        return panel;
    }

    private Control BuildReceiveCard()
    {
        Panel card = Card(LocaleService.T("restock.receiveStock", "Receive Stock"), "Add supplier deliveries into stock and update product cost.");
        TableLayoutPanel form = FormGrid(6);
        int r = 0;
        AddField(form, r++, LocaleService.T("restock.product", "Product"), _products, _receiveStockInfo);
        AddField(form, r++, LocaleService.T("restock.supplier", "Supplier"), _supplier);
        AddField(form, r++, LocaleService.T("restock.quantity", "Quantity received"), _quantity);
        AddField(form, r++, LocaleService.T("restock.costPriceKsh", "New cost price"), _cost);
        AddField(form, r++, LocaleService.T("restock.note", "Note (optional)"), _note);

        Button post = Theme.ActionButton(LocaleService.T("restock.postStockReceipt", "Post Stock Receipt"), "add", true);
        post.AutoSize = false;
        post.Height = 38;
        post.Width = 180;
        post.Margin = new Padding(0, 10, 0, 0);
        post.Click += PostReceipt;
        FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, AutoSize = true, Margin = Padding.Empty };
        actions.Controls.Add(post);

        form.Controls.Add(new Label { Text = "", AutoSize = true }, 0, r);
        form.Controls.Add(actions, 1, r);

        card.Controls.Add(form);
        return card;
    }

    private Control BuildAdjustCard()
    {
        Panel card = Card(LocaleService.T("restock.adjustStock", "Adjust Stock"), "Record damage, expiry, theft, count corrections, or found stock.");
        TableLayoutPanel form = FormGrid(5);
        int r = 0;
        AddField(form, r++, LocaleService.T("restock.product", "Product"), _adjustProducts, _adjustStockInfo);
        AddField(form, r++, LocaleService.T("restock.reason", "Reason"), _reason);
        AddField(form, r++, LocaleService.T("restock.quantityPlusMinus", "Quantity (+/-)"), _adjustQuantity);
        AddField(form, r++, LocaleService.T("restock.note", "Note (optional)"), _adjustNote);

        _reason.Items.Clear();
        _reason.Items.AddRange(new object[] { "Damaged", "Expired", "Theft", "Count Correction", "Found" });
        _reason.SelectedIndex = 0;

        Button post = Theme.ActionButton(LocaleService.T("restock.postAdjustment", "Post Adjustment"), "add", true);
        post.AutoSize = false;
        post.Height = 38;
        post.Width = 170;
        post.Margin = new Padding(0, 10, 0, 0);
        post.Click += PostAdjustment;
        FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, AutoSize = true, Margin = Padding.Empty };
        actions.Controls.Add(post);

        form.Controls.Add(new Label { Text = "", AutoSize = true }, 0, r);
        form.Controls.Add(actions, 1, r);

        card.Controls.Add(form);
        return card;
    }

    private static Panel Card(string title, string subtitle)
    {
        Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(16) };
        Label heading = new Label { Text = title, Font = Theme.Sans(13F, FontStyle.Bold), ForeColor = Theme.Ink, AutoSize = true, Dock = DockStyle.Top };
        Label sub = new Label { Text = subtitle, Font = Theme.SmallFont, ForeColor = Theme.Muted, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 2, 0, 10) };
        card.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
        card.Controls.Add(sub);
        card.Controls.Add(heading);
        return card;
    }

    private static TableLayoutPanel FormGrid(int rows)
    {
        TableLayoutPanel grid = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty, Padding = Padding.Empty };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < rows; i++) grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        return grid;
    }

    private static void AddField(TableLayoutPanel grid, int row, string caption, Control control, Label hint = null)
    {
        Label label = new Label { Text = caption, AutoSize = true, ForeColor = Theme.Muted, Font = Theme.SmallFont, Margin = new Padding(0, 8, 8, 0) };
        control.Margin = new Padding(0, 4, 0, 2);
        control.Dock = DockStyle.Top;
        grid.Controls.Add(label, 0, row);
        if (hint == null)
        {
            grid.Controls.Add(control, 1, row);
        }
        else
        {
            FlowLayoutPanel wrap = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
            wrap.Controls.Add(control);
            wrap.Controls.Add(hint);
            grid.Controls.Add(wrap, 1, row);
        }
    }

    private Control BuildMovementsArea()
    {
        TableLayoutPanel panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background,
            Padding = new Padding(16, 0, 16, 12),
            Margin = Padding.Empty
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        Label title = new Label { Text = LocaleService.T("restock.recentStockMovements", "Recent Stock Movements"), Font = Theme.SectionFont, ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty };
        panel.Controls.Add(title, 0, 0);

        Panel gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(8), Margin = Padding.Empty };
        Theme.StyleGrid(_movements);
        _movements.Dock = DockStyle.Fill;
        _movements.Margin = Padding.Empty;
        _movements.RowTemplate.Height = 32;
        _movements.ColumnHeadersHeight = 34;
        _movements.AutoGenerateColumns = false;
        _movements.Columns.Clear();
        _movements.Columns.Add(new DataGridViewTextBoxColumn { Name = "Date", HeaderText = LocaleService.T("restock.date", "Date"), Width = 170, ReadOnly = true });
        _movements.Columns.Add(new DataGridViewTextBoxColumn { Name = "Product", HeaderText = LocaleService.T("restock.product", "Product"), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 180, ReadOnly = true });
        _movements.Columns.Add(new DataGridViewTextBoxColumn { Name = "Change", HeaderText = LocaleService.T("restock.change", "Change"), Width = 90, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _movements.Columns.Add(new DataGridViewTextBoxColumn { Name = "Reason", HeaderText = LocaleService.T("restock.reason", "Reason"), Width = 140, ReadOnly = true });
        _movements.Columns.Add(new DataGridViewTextBoxColumn { Name = "Reference", HeaderText = LocaleService.T("restock.reference", "Reference"), Width = 260, ReadOnly = true });
        _movements.CellFormatting += MovementsCellFormatting;
        gridHost.Controls.Add(_movements);
        panel.Controls.Add(gridHost, 0, 1);

        Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(10, 0, 10, 0), Margin = Padding.Empty };
        footer.Controls.Add(_footer);
        panel.Controls.Add(footer, 0, 2);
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

        _products.SelectedIndexChanged += (s, e) => UpdateProductInfo(_products, _receiveStockInfo, showCost: true);
        _adjustProducts.SelectedIndexChanged += (s, e) => UpdateProductInfo(_adjustProducts, _adjustStockInfo, showCost: false);

        if (_productList.Count == 0) return;
        Product selected = selectedId > 0 ? _productList.FirstOrDefault(p => p.Id == selectedId) : _productList.FirstOrDefault();
        int index = selected == null ? 0 : Math.Max(0, _productList.IndexOf(selected));
        _products.SelectedIndex = index;
        _adjustProducts.SelectedIndex = index;
        UpdateProductInfo(_products, _receiveStockInfo, showCost: true);
        UpdateProductInfo(_adjustProducts, _adjustStockInfo, showCost: false);
    }

    private void UpdateProductInfo(ComboBox combo, Label label, bool showCost)
    {
        Product product = SelectedProduct(combo);
        if (product == null) { label.Text = ""; return; }
        string stock = "Current stock: " + product.StockLevel;
        string sku = string.IsNullOrWhiteSpace(product.Sku) ? "" : "  |  SKU: " + product.Sku;
        string cost = showCost ? "  |  Cost: " + Theme.Money(product.Cost) : "";
        label.Text = stock + sku + cost;
        if (showCost) _cost.Value = Math.Max(_cost.Minimum, Math.Min(_cost.Maximum, product.Cost));
    }

    private Product SelectedProduct(ComboBox combo)
    {
        if (combo.SelectedValue == null) return null;
        if (combo.SelectedValue is int idInt) return _productList.FirstOrDefault(p => p.Id == idInt);
        if (int.TryParse(combo.SelectedValue.ToString(), out int id)) return _productList.FirstOrDefault(p => p.Id == id);
        return combo.SelectedItem as Product;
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
            _movements.Rows.Add(FormatDate(row["CreatedAt"]), row["Product"].ToString(), (change > 0 ? "+" : string.Empty) + change, row["Reason"].ToString(), ShortReference(row["Reference"].ToString()));
        }

        decimal received = Convert.ToDecimal(Database.Scalar(@"SELECT IFNULL(SUM(Change),0) FROM StockMovements WHERE date(CreatedAt)=date('now','localtime') AND Change>0"));
        decimal sold = Math.Abs(Convert.ToDecimal(Database.Scalar(@"SELECT IFNULL(SUM(Change),0) FROM StockMovements WHERE date(CreatedAt)=date('now','localtime') AND lower(Reason)='sale'")));
        _statReceived.Text = "+" + received.ToString("0");
        _statSold.Text = sold.ToString("0");
        _statMovements.Text = table.Rows.Count.ToString();
        _footer.Text = string.Format(LocaleService.T("restock.receivedTodaySoldToday", "Received today: +{0:0}   |   Sold today: {1:0}   |   Showing latest {2} movements"), received, sold, table.Rows.Count);
    }

    private static string FormatDate(object value)
    {
        if (value == null || value == DBNull.Value) return string.Empty;
        if (DateTime.TryParse(value.ToString(), out DateTime date)) return date.ToString("dd MMM yyyy, HH:mm");
        return value.ToString();
    }

    // Read the committed level inside the active transaction; the form's Product copy may be stale.
    private static int ReadStock(SqliteConnection connection, SqliteTransaction transaction, int productId)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT StockLevel FROM Products WHERE Id = @id";
        command.Parameters.AddWithValue("@id", productId);
        object value = command.ExecuteScalar();
        if (value == null || value == DBNull.Value)
            throw new InvalidOperationException(LocaleService.T("restock.stockChangedWhilePosting", "Stock changed while posting the receipt."));
        return Convert.ToInt32(value);
    }

    private static string ShortReference(string reference)
    {
        string value = (reference ?? string.Empty).Trim();
        if (value.Length == 0) return "—";
        return value;
    }

    private void MovementsCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        if (_movements.Columns[e.ColumnIndex].Name != "Change") return;
        string reason = _movements.Rows[e.RowIndex].Cells[3].Value?.ToString() ?? string.Empty;
        bool adjustment = new[] { "Damaged", "Expired", "Theft", "Count Correction", "Found" }.Any(item => string.Equals(item, reason, StringComparison.OrdinalIgnoreCase));
        string text = e.Value?.ToString() ?? string.Empty;
        bool positive = text.StartsWith("+");
        e.CellStyle.ForeColor = adjustment ? Theme.Danger : positive ? Theme.Success : Theme.Muted;
        e.CellStyle.Font = Theme.SectionFont;
        e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
    }

    private void PostReceipt(object sender, EventArgs e)
    {
        Product product = SelectedProduct(_products);
        if (product == null) { MessageBox.Show(LocaleService.T("restock.chooseProduct", "Choose a product."), LocaleService.T("restock.receiveStock", "Receive Stock"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        int quantity = Convert.ToInt32(_quantity.Value);
        decimal cost = _cost.Value;
        string supplier = string.IsNullOrWhiteSpace(_supplier.Text) ? "—" : _supplier.Text.Trim();
        string note = string.IsNullOrWhiteSpace(_note.Text) ? string.Empty : " - " + _note.Text.Trim();
        string reference = supplier + note;
        int before;
        int after;

        using SqliteConnection connection = Database.Open();
        // BEGIN IMMEDIATE locks writers before we read/compare stock levels.
        using SqliteTransaction transaction = connection.BeginTransaction(deferred: false);
        try
        {
            before = ReadStock(connection, transaction, product.Id);
            after = before + quantity;
            using (SqliteCommand update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = "UPDATE Products SET StockLevel = @after, Cost = @cost WHERE Id = @id AND StockLevel = @before";
                update.Parameters.AddWithValue("@after", after);
                update.Parameters.AddWithValue("@cost", cost);
                update.Parameters.AddWithValue("@id", product.Id);
                update.Parameters.AddWithValue("@before", before);
                if (update.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException(LocaleService.T("restock.stockChangedWhilePosting", "Stock changed while posting the receipt."));
            }
            using (SqliteCommand movement = connection.CreateCommand()) { movement.Transaction = transaction; movement.CommandText = @"INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt) VALUES(@id, @change, 'Restock', @reference, @date)"; movement.Parameters.AddWithValue("@id", product.Id); movement.Parameters.AddWithValue("@change", quantity); movement.Parameters.AddWithValue("@reference", reference); movement.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")); movement.ExecuteNonQuery(); }
            AuditService.Log(connection, transaction, "Stock", product.Id.ToString(), "Restock", AppSession.CashierName, reference, afterJson: $"{{\"qty\":{quantity},\"after\":{after}}}");
            transaction.Commit();
            LoadProducts(product.Id); LoadMovements();
            MessageBox.Show(string.Format(LocaleService.T("restock.stockUpdatedReceipt", "Stock updated: {0} {1} -> {2} (+{3})"), product.Name, before, after, quantity), LocaleService.T("restock.stockUpdated", "Stock Updated"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            ClearReceipt();
        }
        catch (Exception exception)
        {
            try { transaction.Rollback(); } catch { }
            MessageBox.Show(LocaleService.T("restock.stockReceiptRolledBack", "Stock receipt was rolled back.") + "\n\n" + exception.Message, LocaleService.T("restock.transactionFailed", "Transaction Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void PostAdjustment(object sender, EventArgs e)
    {
        Product product = SelectedProduct(_adjustProducts);
        if (product == null) { MessageBox.Show(LocaleService.T("restock.chooseProduct", "Choose a product."), LocaleService.T("restock.adjustStock", "Adjust Stock"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (_reason.SelectedItem == null) { MessageBox.Show(LocaleService.T("restock.chooseReason", "Choose a reason for the adjustment."), LocaleService.T("restock.adjustStock", "Adjust Stock"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        int change = Convert.ToInt32(_adjustQuantity.Value);
        if (change == 0) { MessageBox.Show(LocaleService.T("restock.quantityCannotBeZero", "Quantity cannot be zero."), LocaleService.T("restock.adjustStock", "Adjust Stock"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        string reason = _reason.SelectedItem.ToString();
        // Fast UI feedback only; the authoritative check is repeated after reading the committed value.
        if (product.StockLevel + change < 0) { MessageBox.Show(LocaleService.T("restock.adjustmentWouldMakeStockNegative", "Adjustment would make stock negative."), LocaleService.T("restock.adjustStock", "Adjust Stock"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        string reference = string.IsNullOrWhiteSpace(_adjustNote.Text) ? "—" : _adjustNote.Text.Trim();
        int before;
        int after;

        using SqliteConnection connection = Database.Open();
        // BEGIN IMMEDIATE locks writers before we read/compare stock levels.
        using SqliteTransaction transaction = connection.BeginTransaction(deferred: false);
        try
        {
            before = ReadStock(connection, transaction, product.Id);
            after = before + change;
            if (after < 0)
                throw new InvalidOperationException(LocaleService.T("restock.adjustmentWouldMakeStockNegative", "Adjustment would make stock negative."));
            using (SqliteCommand update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = "UPDATE Products SET StockLevel = @after WHERE Id = @id AND StockLevel = @before AND @after >= 0";
                update.Parameters.AddWithValue("@after", after);
                update.Parameters.AddWithValue("@id", product.Id);
                update.Parameters.AddWithValue("@before", before);
                if (update.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException(LocaleService.T("restock.stockChangedWhilePosting", "Stock changed while posting the adjustment."));
            }
            using (SqliteCommand movement = connection.CreateCommand()) { movement.Transaction = transaction; movement.CommandText = @"INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt) VALUES(@id, @change, @reason, @reference, @date)"; movement.Parameters.AddWithValue("@id", product.Id); movement.Parameters.AddWithValue("@change", change); movement.Parameters.AddWithValue("@reason", reason); movement.Parameters.AddWithValue("@reference", reference); movement.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")); movement.ExecuteNonQuery(); }
            AuditService.Log(connection, transaction, "Stock", product.Id.ToString(), "Adjust", AppSession.CashierName, reason, afterJson: $"{{\"change\":{change},\"after\":{after}}}");
            transaction.Commit();
            LoadProducts(product.Id); LoadMovements();
            MessageBox.Show(string.Format(LocaleService.T("restock.stockUpdatedAdjustment", "Stock updated: {0} {1} -> {2} ({3})"), product.Name, before, after, change.ToString("+0;-0;0")), LocaleService.T("restock.adjustmentPosted", "Adjustment Posted"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            _adjustNote.Clear(); _reason.SelectedIndex = 0; _adjustQuantity.Value = -1;
        }
        catch (Exception exception)
        {
            try { transaction.Rollback(); } catch { }
            MessageBox.Show(LocaleService.T("restock.adjustmentRolledBack", "Adjustment was rolled back.") + "\n\n" + exception.Message, LocaleService.T("restock.transactionFailed", "Transaction Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearReceipt() { _supplier.Clear(); _note.Clear(); _quantity.Value = 1; _cost.Value = 0; }
}
