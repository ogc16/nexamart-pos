using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class CustomersForm : Form
{
    private readonly DataGridView _grid = new DataGridView();
    private readonly TextBox _search = new TextBox { Font = Theme.UiFont, Dock = DockStyle.Fill };
    private readonly ListView _sales = Theme.CreateListView();
    private readonly Label _detailName = Theme.Heading("Select a customer");
    private readonly Label _detailContact = Theme.Caption("Customer transactions appear below");

    public CustomersForm()
    {
        Text = "Customers";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        LoadCustomers();
    }

    private void BuildInterface()
    {
        Panel top = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, Padding = new Padding(14, 12, 0, 0) };
        _search.Location = new Point(14, 13);
        _search.Size = new Size(280, 30);
        _search.PlaceholderText = "Search name or phone...";
        _search.TextChanged += (s, e) => LoadCustomers();

        Button add = Theme.ActionButton("Add Customer", "add", true);
        add.Location = new Point(320, 7);
        add.Click += (s, e) => AddCustomer();
        Button edit = Theme.ActionButton("Edit", "edit");
        edit.Location = new Point(440, 7);
        edit.Click += (s, e) => EditCustomer();
        Button delete = Theme.ActionButton("Delete", "delete");
        delete.Location = new Point(545, 7);
        delete.Click += (s, e) => DeleteCustomer();
        top.Controls.AddRange(new Control[] { _search, add, edit, delete });
        Controls.Add(top);

        SplitContainer split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 340,
            BackColor = Theme.Border
        };
        split.Panel1.BackColor = Color.White;
        split.Panel2.BackColor = Theme.Background;

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", Width = 55 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 190 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Phone", DataPropertyName = "Phone", Width = 140 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Email", DataPropertyName = "Email", Width = 260 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Joined", DataPropertyName = "CreatedAt", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Total Spend", DataPropertyName = "TotalSpend", Width = 130,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "KSh N2", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.SelectionChanged += (s, e) => LoadCustomerSales();
        split.Panel1.Controls.Add(_grid);

        Panel detail = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18, 14, 18, 14), BackColor = Color.White };
        _detailName.Location = new Point(18, 14);
        _detailContact.Location = new Point(18, 48);
        _sales.Location = new Point(18, 82);
        _sales.Size = new Size(760, 210);
        _sales.Columns.Add("Invoice", 150);
        _sales.Columns.Add("Date", 160);
        _sales.Columns.Add("Items", 70, HorizontalAlignment.Right);
        _sales.Columns.Add("Total", 130, HorizontalAlignment.Right);
        _sales.Columns.Add("Payment", 100);
        detail.Controls.AddRange(new Control[] { _detailName, _detailContact, _sales });
        split.Panel2.Controls.Add(detail);

        Controls.Add(split);
    }

    private void LoadCustomers()
    {
        _grid.DataSource = Database.GetCustomers(_search.Text.Trim());
    }

    private Customer SelectedCustomer()
    {
        return _grid.CurrentRow?.DataBoundItem as Customer;
    }

    private void LoadCustomerSales()
    {
        Customer customer = SelectedCustomer();
        _sales.Items.Clear();
        if (customer == null) return;

        _detailName.Text = customer.Name;
        _detailContact.Text = $"{customer.Phone}   |   {customer.Email}   |   Lifetime spend: {Theme.Money(customer.TotalSpend)}";

        DataTable table = Database.Query(@"SELECT s.InvoiceNo, s.SaleDate, s.Total, s.PaymentMethod,
                                           (SELECT COUNT(*) FROM SaleItems i WHERE i.SaleId = s.Id) AS Items
                                           FROM Sales s WHERE s.CustomerId = @id ORDER BY s.SaleDate DESC LIMIT 12",
            command => command.Parameters.AddWithValue("@id", customer.Id));

        foreach (DataRow row in table.Rows)
        {
            ListViewItem item = new ListViewItem(row["InvoiceNo"].ToString(), "sale");
            item.SubItems.Add(Convert.ToDateTime(row["SaleDate"]).ToString("dd MMM yyyy HH:mm"));
            item.SubItems.Add(row["Items"].ToString());
            item.SubItems.Add(Theme.Money(Convert.ToDecimal(row["Total"])));
            item.SubItems.Add(row["PaymentMethod"].ToString());
            _sales.Items.Add(item);
        }
    }

    private void AddCustomer()
    {
        CustomerEditForm dialog = new CustomerEditForm();
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadCustomers();
    }

    private void EditCustomer()
    {
        Customer customer = SelectedCustomer();
        if (customer == null)
        {
            MessageBox.Show("Select a customer first.", "Edit Customer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        CustomerEditForm dialog = new CustomerEditForm(customer);
        if (dialog.ShowDialog(this) == DialogResult.OK) LoadCustomers();
    }

    private void DeleteCustomer()
    {
        Customer customer = SelectedCustomer();
        if (customer == null)
        {
            MessageBox.Show("Select a customer first.", "Delete Customer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        DialogResult answer = MessageBox.Show($"Delete '{customer.Name}'?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        try
        {
            Database.Execute("DELETE FROM Customers WHERE Id = @id", command => command.Parameters.AddWithValue("@id", customer.Id));
            LoadCustomers();
        }
        catch (Exception exception)
        {
            MessageBox.Show("This customer has sales history and cannot be deleted.\n\n" + exception.Message,
                "Referential Integrity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
