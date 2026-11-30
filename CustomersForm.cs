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
        SplitContainer split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 340,
            BackColor = Theme.Border
        };
        split.Panel1.BackColor = Theme.Paper;
        split.Panel2.BackColor = Theme.Background;

        TableLayoutPanel listHost = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        listHost.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        listHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel toolbar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = new Padding(16, 10, 16, 10)
        };
        toolbar.Paint += (sender, e) =>
        {
            using Pen pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, toolbar.Height - 1, toolbar.Width, toolbar.Height - 1);
        };

        TableLayoutPanel toolbarLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _search.Dock = DockStyle.Fill;
        _search.Margin = new Padding(0, 6, 16, 6);
        _search.PlaceholderText = "Search name or phone...";
        _search.TextChanged += (s, e) => LoadCustomers();
        toolbarLayout.Controls.Add(_search, 0, 0);

        FlowLayoutPanel actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        Button add = Theme.ActionButton("Add Customer", "add", true);
        add.AutoSize = false;
        add.Size = new Size(140, 36);
        add.Margin = new Padding(8, 6, 0, 0);
        add.Click += (s, e) => AddCustomer();
        Button edit = Theme.ActionButton("Edit", "edit");
        edit.AutoSize = false;
        edit.Size = new Size(88, 36);
        edit.Margin = new Padding(8, 6, 0, 0);
        edit.Click += (s, e) => EditCustomer();
        Button delete = Theme.ActionButton("Delete", "delete");
        delete.AutoSize = false;
        delete.Size = new Size(94, 36);
        delete.Margin = new Padding(8, 6, 0, 0);
        delete.Click += (s, e) => DeleteCustomer();
        actions.Controls.Add(add);
        actions.Controls.Add(edit);
        actions.Controls.Add(delete);
        toolbarLayout.Controls.Add(actions, 1, 0);
        toolbar.Controls.Add(toolbarLayout);
        listHost.Controls.Add(toolbar, 0, 0);

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = Padding.Empty;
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
        listHost.Controls.Add(_grid, 0, 1);
        split.Panel1.Controls.Add(listHost);

        Panel detail = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18, 14, 18, 14), BackColor = Theme.Paper };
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
