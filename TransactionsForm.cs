using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class TransactionsForm : Form
{
    private readonly DateTimePicker _from = new DateTimePicker { Font = Theme.UiFont, Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly DateTimePicker _to = new DateTimePicker { Font = Theme.UiFont, Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly ListView _sales = Theme.CreateListView();
    private readonly ListView _items = Theme.CreateListView();
    private readonly Label _header = Theme.Heading("Select a transaction");
    private readonly Label _totals = Theme.Caption("Sale totals appear here");

    public TransactionsForm()
    {
        Text = "Sales History";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        _from.Value = DateTime.Today.AddDays(-30);
        _to.Value = DateTime.Today.AddDays(1);
        BuildInterface();
        ApplyFilter();
    }

    private void BuildInterface()
    {
        Panel filters = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, Padding = new Padding(16, 14, 0, 0) };
        Label fromLabel = new Label { Text = "From", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(16, 19), AutoSize = true };
        _from.Location = new Point(52, 13);
        Label toLabel = new Label { Text = "To", Font = Theme.SmallFont, ForeColor = Theme.Muted, Location = new Point(200, 19), AutoSize = true };
        _to.Location = new Point(224, 13);
        Button apply = Theme.ActionButton("Apply Filter", "search", true);
        apply.Location = new Point(372, 7);
        apply.Click += (s, e) => ApplyFilter();
        Button today = Theme.ActionButton("Today", "clock");
        today.Location = new Point(510, 7);
        today.Click += (s, e) => { _from.Value = DateTime.Today; _to.Value = DateTime.Today.AddDays(1); ApplyFilter(); };
        filters.Controls.AddRange(new Control[] { fromLabel, _from, toLabel, _to, apply, today });
        Controls.Add(filters);

        SplitContainer split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 620,
            BackColor = Theme.Border
        };
        split.Panel1.BackColor = Color.White;
        split.Panel2.BackColor = Theme.Background;

        _sales.Dock = DockStyle.Fill;
        _sales.BackColor = Color.White;
        _sales.Columns.Add("Invoice", 155);
        _sales.Columns.Add("Date", 155);
        _sales.Columns.Add("Customer", 170);
        _sales.Columns.Add("Items", 65, HorizontalAlignment.Right);
        _sales.Columns.Add("Total", 120, HorizontalAlignment.Right);
        _sales.Columns.Add("Payment", 95);
        _sales.SelectedIndexChanged += (s, e) => LoadSaleDetail();
        split.Panel1.Controls.Add(_sales);

        Panel detail = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18, 14, 18, 14), BackColor = Color.White };
        _header.Location = new Point(18, 14);
        _totals.Location = new Point(18, 50);
        _items.Location = new Point(18, 86);
        _items.Size = new Size(460, 240);
        _items.Columns.Add("Product", 250);
        _items.Columns.Add("Qty", 55, HorizontalAlignment.Right);
        _items.Columns.Add("Unit Price", 100, HorizontalAlignment.Right);
        _items.Columns.Add("Line Total", 110, HorizontalAlignment.Right);

        Button receipt = Theme.ActionButton("View Receipt", "receipt", true);
        receipt.Location = new Point(18, 344);
        receipt.Click += (s, e) =>
        {
            if (_sales.SelectedItems.Count > 0)
                new ReceiptForm(_sales.SelectedItems[0].Text).ShowDialog(this);
        };
        detail.Controls.AddRange(new Control[] { _header, _totals, _items, receipt });
        split.Panel2.Controls.Add(detail);

        Controls.Add(split);
    }

    public void ApplyFilter()
    {
        _sales.Items.Clear();
        DataTable table = Database.Query(@"SELECT s.Id, s.InvoiceNo, s.SaleDate, c.Name AS Customer, s.Total, s.PaymentMethod,
                                           (SELECT COUNT(*) FROM SaleItems i WHERE i.SaleId = s.Id) AS Items
                                           FROM Sales s JOIN Customers c ON c.Id = s.CustomerId
                                           WHERE date(s.SaleDate) BETWEEN @from AND @to
                                           ORDER BY s.SaleDate DESC",
            command =>
            {
                command.Parameters.AddWithValue("@from", _from.Value.Date.ToString("yyyy-MM-dd"));
                command.Parameters.AddWithValue("@to", _to.Value.Date.ToString("yyyy-MM-dd"));
            });

        foreach (DataRow row in table.Rows)
        {
            ListViewItem item = new ListViewItem(row["InvoiceNo"].ToString(), "receipt") { Tag = row["Id"] };
            item.SubItems.Add(Convert.ToDateTime(row["SaleDate"]).ToString("dd MMM yyyy HH:mm"));
            item.SubItems.Add(row["Customer"].ToString());
            item.SubItems.Add(row["Items"].ToString());
            item.SubItems.Add(Theme.Money(Convert.ToDecimal(row["Total"])));
            item.SubItems.Add(row["PaymentMethod"].ToString());
            _sales.Items.Add(item);
        }

        if (_sales.Items.Count > 0) _sales.Items[0].Selected = true;
        else
        {
            _header.Text = "No transactions in range";
            _totals.Text = "Adjust the date filter to see sales";
            _items.Items.Clear();
        }
    }

    private void LoadSaleDetail()
    {
        if (_sales.SelectedItems.Count == 0) return;
        long id = Convert.ToInt64(_sales.SelectedItems[0].Tag);
        _header.Text = _sales.SelectedItems[0].Text;

        DataTable sale = Database.Query(@"SELECT s.SubTotal, s.Tax, s.Discount, s.Total, s.PaymentMethod, c.Name AS Customer
                                          FROM Sales s JOIN Customers c ON c.Id = s.CustomerId WHERE s.Id = @id",
            command => command.Parameters.AddWithValue("@id", id));
        if (sale.Rows.Count > 0)
        {
            DataRow row = sale.Rows[0];
            _totals.Text = $"Customer: {row["Customer"]}   |   Payment: {row["PaymentMethod"]}   |   " +
                           $"Subtotal {Theme.Money(Convert.ToDecimal(row["SubTotal"]))}   |   " +
                           $"VAT {Theme.Money(Convert.ToDecimal(row["Tax"]))}   |   " +
                           $"TOTAL {Theme.Money(Convert.ToDecimal(row["Total"]))}";
        }

        _items.Items.Clear();
        DataTable lines = Database.Query("SELECT ProductName, Quantity, UnitPrice, LineTotal FROM SaleItems WHERE SaleId = @id",
            command => command.Parameters.AddWithValue("@id", id));
        foreach (DataRow line in lines.Rows)
        {
            ListViewItem item = new ListViewItem(line["ProductName"].ToString(), "product");
            item.SubItems.Add(line["Quantity"].ToString());
            item.SubItems.Add(Theme.Money(Convert.ToDecimal(line["UnitPrice"])));
            item.SubItems.Add(Theme.Money(Convert.ToDecimal(line["LineTotal"])));
            _items.Items.Add(item);
        }
    }
}
