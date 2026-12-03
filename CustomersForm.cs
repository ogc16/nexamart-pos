using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class CustomersForm : Form
{
    private readonly DataGridView _grid = new DataGridView();
    private readonly TextBox _search = Theme.SearchBox(LocaleService.T("customers.search_placeholder", "Search by name, phone, or email..."));
    private readonly ListView _sales = Theme.CreateListView();
    private readonly Label _detailName = new Label { Text = LocaleService.T("customers.detail.select", "Select a customer"), Font = Theme.Sans(14F, FontStyle.Bold), ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 30 };
    private readonly Label _detailContact = new Label { Text = LocaleService.T("customers.detail.placeholder", "Customer details and recent sales appear here"), Font = Theme.SmallFont, ForeColor = Theme.Muted, Dock = DockStyle.Top, Height = 24 };
    private readonly Label _count = new Label { Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _totalLbl = Stat("0", LocaleService.T("customers.stat.customers", "Customers"));
    private readonly Label _spendLbl = Stat(Theme.Money(0), LocaleService.T("customers.stat.total_spend", "Total Spend"));
    private SplitContainer _split;
    private int _pendingSplitDistance = 680;

    public CustomersForm()
    {
        Text = LocaleService.T("customers.title", "Customers");
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        LoadCustomers();
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Theme.Background, Margin = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        root.Controls.Add(BuildStats(), 0, 0);
        root.Controls.Add(BuildToolbar(), 0, 1);
        root.Controls.Add(BuildBody(), 0, 2);
        root.Controls.Add(BuildFooter(), 0, 3);
        Controls.Add(root);
    }

    private Control BuildStats()
    {
        TableLayoutPanel panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(16, 12, 16, 0), Margin = Padding.Empty };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        panel.Controls.Add(StatCard(_totalLbl, Theme.Primary), 0, 0);
        panel.Controls.Add(StatCard(_spendLbl, Theme.Success), 1, 0);
        return panel;
    }

    private static Label Stat(string value, string caption) => new Label { Text = value, Tag = caption, Font = Theme.Sans(16F, FontStyle.Bold), ForeColor = Theme.Ink, AutoSize = true };
    private static Panel StatCard(Label value, Color accent)
    {
        Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12, 8, 12, 8) };
        Panel bar = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent };
        Label cap = new Label { Text = value.Tag?.ToString() ?? "", Dock = DockStyle.Bottom, Height = 18, Font = Theme.SmallFont, ForeColor = Theme.Muted };
        value.Dock = DockStyle.Fill; value.AutoSize = false; value.TextAlign = ContentAlignment.MiddleLeft;
        card.Controls.Add(value); card.Controls.Add(cap); card.Controls.Add(bar);
        return card;
    }

    private Control BuildToolbar()
    {
        Panel bar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 10, 16, 10), Margin = new Padding(16, 0, 16, 12) };
        TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));

        _search.Dock = DockStyle.Fill; _search.Margin = new Padding(0, 2, 10, 2);
        _search.TextChanged += (s, e) => LoadCustomers();
        Button add = MkBtn(LocaleService.T("customers.button.add", "Add Customer"), true); add.Click += (s, e) => AddCustomer();
        Button edit = MkBtn(LocaleService.T("customers.button.edit", "Edit"), false); edit.Click += (s, e) => EditCustomer();
        Button del = MkBtn(LocaleService.T("customers.button.delete", "Delete"), false); del.Click += (s, e) => DeleteCustomer();
        layout.Controls.Add(_search, 0, 0); layout.Controls.Add(add, 1, 0); layout.Controls.Add(edit, 2, 0); layout.Controls.Add(del, 3, 0);
        bar.Controls.Add(layout);
        return bar;
    }

    private static Button MkBtn(string text, bool primary)
    {
        Button b = Theme.ActionButton(text, primary ? "add" : "product", primary);
        b.Dock = DockStyle.Fill; b.AutoSize = false; b.MinimumSize = Size.Empty; b.Margin = new Padding(0, 2, 8, 2);
        return b;
    }

    private Control BuildBody()
    {
        _split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterWidth = 16, BackColor = Theme.Background, Margin = new Padding(16, 0, 16, 0) };
        _split.Panel1MinSize = 0;
        _split.Panel2MinSize = 0;
        _split.Panel1.BackColor = Color.White; _split.Panel1.Padding = new Padding(12);
        _split.Panel2.BackColor = Color.White; _split.Panel2.Padding = new Padding(14);

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.AutoGenerateColumns = false;
        _grid.ReadOnly = true;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowTemplate.Height = 34; _grid.ColumnHeadersHeight = 36;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("customers.column.name", "Name"), DataPropertyName = "Name", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 140 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("customers.column.phone", "Phone"), DataPropertyName = "Phone", Width = 130 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("customers.column.email", "Email"), DataPropertyName = "Email", Width = 220 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("customers.column.joined", "Joined"), DataPropertyName = "CreatedAt", Width = 110 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("customers.column.total_spend", "Total Spend"), DataPropertyName = "TotalSpend", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.SelectionChanged += (s, e) => LoadCustomerSales();
        _split.Panel1.Controls.Add(_grid);

        Panel detail = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        _sales.Dock = DockStyle.Fill;
        _sales.Columns.Clear();
        _sales.Columns.Add(LocaleService.T("customers.sales.column.invoice", "Invoice"), 130);
        _sales.Columns.Add(LocaleService.T("customers.sales.column.date", "Date"), 140);
        _sales.Columns.Add(LocaleService.T("customers.sales.column.items", "Items"), 60, HorizontalAlignment.Right);
        _sales.Columns.Add(LocaleService.T("customers.sales.column.total", "Total"), 110, HorizontalAlignment.Right);
        _sales.Columns.Add(LocaleService.T("customers.sales.column.payment", "Payment"), 90);
        detail.Controls.Add(_sales);
        detail.Controls.Add(_detailContact);
        detail.Controls.Add(_detailName);
        _split.Panel2.Controls.Add(detail);
        return _split;
    }

    private Control BuildFooter()
    {
        Panel f = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 0, 16, 0), Margin = Padding.Empty };
        f.Controls.Add(_count);
        return f;
    }

    private void LoadCustomers()
    {
        var list = Database.GetCustomers(_search.Text.Trim());
        _grid.DataSource = null;
        _grid.DataSource = list;
        _totalLbl.Text = list.Count.ToString();
        decimal spend = 0m;
        foreach (var c in list) spend += c.TotalSpend;
        _spendLbl.Text = Theme.Money(spend);
        _count.Text = string.Format(LocaleService.T("customers.count", "{0} customer(s)"), list.Count);
        if (list.Count > 0 && _grid.Rows.Count > 0) _grid.Rows[0].Selected = true;
        else ClearDetail();
    }

    private Customer SelectedCustomer() => _grid.CurrentRow?.DataBoundItem as Customer;

    private void LoadCustomerSales()
    {
        Customer customer = SelectedCustomer();
        _sales.Items.Clear();
        if (customer == null) { ClearDetail(); return; }
        _detailName.Text = customer.Name;
        _detailContact.Text = string.Format(LocaleService.T("customers.detail.lifetime_spend", "{0}   |   {1}   |   Lifetime spend: {2}"), customer.Phone, customer.Email, Theme.Money(customer.TotalSpend));
        DataTable table = Database.Query(@"SELECT s.InvoiceNo, s.SaleDate, s.Total, s.PaymentMethod,
                                           (SELECT COUNT(*) FROM SaleItems i WHERE i.SaleId = s.Id) AS Items
                                           FROM Sales s WHERE s.CustomerId = @id ORDER BY s.SaleDate DESC LIMIT 12",
            c => c.Parameters.AddWithValue("@id", customer.Id));
        foreach (DataRow row in table.Rows)
        {
            ListViewItem item = new ListViewItem(Convert.ToString(row["InvoiceNo"]), "sale");
            item.SubItems.Add(Convert.ToDateTime(row["SaleDate"]).ToString("dd MMM yyyy HH:mm"));
            item.SubItems.Add(Convert.ToString(row["Items"]));
            item.SubItems.Add(Theme.Money(Convert.ToDecimal(row["Total"])));
            item.SubItems.Add(Convert.ToString(row["PaymentMethod"]));
            _sales.Items.Add(item);
        }
        _count.Text = string.Format(LocaleService.T("customers.count_with_selection", "{0} customer(s) | {1}: {2} recent sale(s)"), _grid.Rows.Count, customer.Name, _sales.Items.Count);
    }

    private void ClearDetail()
    {
        _detailName.Text = LocaleService.T("customers.detail.select", "Select a customer");
        _detailContact.Text = LocaleService.T("customers.detail.placeholder", "Customer details and recent sales appear here");
        _sales.Items.Clear();
    }

    private void AddCustomer() { using CustomerEditForm dialog = new CustomerEditForm(); if (dialog.ShowDialog(this) == DialogResult.OK) LoadCustomers(); }
    private void EditCustomer()
    {
        Customer c = SelectedCustomer(); if (c == null) { MessageBox.Show(LocaleService.T("customers.message.select_first", "Select a customer first."), LocaleService.T("customers.message.edit_title", "Edit Customer"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using CustomerEditForm dialog = new CustomerEditForm(c); if (dialog.ShowDialog(this) == DialogResult.OK) LoadCustomers();
    }
    private void DeleteCustomer()
    {
        Customer c = SelectedCustomer(); if (c == null) { MessageBox.Show(LocaleService.T("customers.message.select_first", "Select a customer first."), LocaleService.T("customers.message.delete_title", "Delete Customer"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (MessageBox.Show(string.Format(LocaleService.T("customers.message.delete_confirm", "Delete '{0}'?"), c.Name), LocaleService.T("customers.message.confirm_delete_title", "Confirm Delete"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { Database.Execute("DELETE FROM Customers WHERE Id=@id", cmd => cmd.Parameters.AddWithValue("@id", c.Id)); LoadCustomers(); }
        catch (Exception ex) { MessageBox.Show(LocaleService.T("customers.message.referential_integrity", "This customer has sales history and cannot be deleted.") + "\n\n" + ex.Message, LocaleService.T("customers.message.referential_integrity_title", "Referential Integrity"), MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplySplit();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ApplySplit();
    }

    private void ApplySplit()
    {
        if (_split == null || !_split.IsHandleCreated || _split.Width <= 0) return;
        try
        {
            _split.Panel1MinSize = 0;
            _split.Panel2MinSize = 0;
            int max = Math.Max(0, _split.Width - _split.SplitterWidth - 300);
            int desired = _pendingSplitDistance > 0 ? _pendingSplitDistance : 680;
            int safe = Math.Max(100, Math.Min(desired, max));
            if (max > 100) _split.SplitterDistance = safe;
        }
        catch { }
    }
}