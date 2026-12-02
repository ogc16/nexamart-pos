using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class TransactionsForm : Form
{
    private readonly DateTimePicker _from = new DateTimePicker
    {
        Font = Theme.UiFont,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd MMM yyyy",
        Width = 140
    };
    private readonly DateTimePicker _to = new DateTimePicker
    {
        Font = Theme.UiFont,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd MMM yyyy",
        Width = 140
    };
    private readonly TextBox _search = Theme.SearchBox("Search invoice, customer, amount...");
    private readonly DataGridView _grid = new DataGridView();
    private readonly DataGridView _items = new DataGridView();
    private readonly Label _detailHeader = Theme.Heading("Select a transaction");
    private readonly Label _detailMeta = Theme.Caption("Sale details appear here");
    private readonly Label _subtotal = ValueLabel("Subtotal");
    private readonly Label _discount = ValueLabel("Discount");
    private readonly Label _vat = ValueLabel("VAT 16%");
    private readonly Label _total = ValueLabel("Total");
    private readonly Label _paidVia = ValueLabel("Paid via");
    private readonly Label _change = ValueLabel("Change");
    private readonly Label _cashier = ValueLabel("Cashier");
    private readonly Label _footer = Theme.Caption("Showing 0 sales");
    private DataTable _currentSales = new DataTable();
    private long _selectedSaleId;
    private string _selectedInvoice = string.Empty;

    public TransactionsForm()
    {
        Text = "Sales History";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        _from.Value = DateTime.Today.AddDays(-30);
        _to.Value = DateTime.Today;
        BuildInterface();
        ApplyFilter();
    }

    private static Label ValueLabel(string text)
    {
        return new Label
        {
            Text = text + ": -",
            Font = Theme.SmallFont,
            ForeColor = Theme.Ink,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.Controls.Add(BuildFilterBar(), 0, 0);

        TableLayoutPanel workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = new Padding(0, 12, 0, 0)
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        workspace.Controls.Add(BuildSalesPanel(), 0, 0);
        workspace.Controls.Add(BuildDetailPanel(), 1, 0);
        root.Controls.Add(workspace, 0, 1);

        Panel footer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = new Padding(16, 0, 16, 0)
        };
        _footer.Dock = DockStyle.Fill;
        _footer.AutoSize = false;
        _footer.TextAlign = ContentAlignment.MiddleLeft;
        _footer.Margin = Padding.Empty;
        footer.Controls.Add(_footer);
        root.Controls.Add(footer, 0, 2);

        Controls.Add(root);
    }

    private Panel BuildFilterBar()
    {
        Panel bar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = new Padding(16, 11, 16, 9)
        };
        bar.Paint += (sender, e) =>
        {
            using Pen pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1);
        };

        FlowLayoutPanel filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        filters.Controls.Add(new Label
        {
            Text = "From",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Margin = new Padding(0, 13, 6, 0)
        });
        filters.Controls.Add(_from);
        filters.Controls.Add(new Label
        {
            Text = "To",
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Margin = new Padding(12, 13, 6, 0)
        });
        filters.Controls.Add(_to);
        filters.Controls.Add(QuickButton("Today", (s, e) =>
        {
            _from.Value = DateTime.Today;
            _to.Value = DateTime.Today;
            ApplyFilter();
        }));
        filters.Controls.Add(QuickButton("This Week", (s, e) =>
        {
            int offset = ((int)DateTime.Today.DayOfWeek + 6) % 7;
            _from.Value = DateTime.Today.AddDays(-offset);
            _to.Value = DateTime.Today;
            ApplyFilter();
        }));
        filters.Controls.Add(QuickButton("This Month", (s, e) =>
        {
            _from.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _to.Value = DateTime.Today;
            ApplyFilter();
        }));
        filters.Controls.Add(QuickButton("Apply", (s, e) => ApplyFilter()));

        _search.Width = 280;
        _search.Margin = new Padding(12, 6, 0, 0);
        _search.TextChanged += (s, e) => ApplyFilter();
        filters.Controls.Add(_search);

        bar.Controls.Add(filters);
        return bar;
    }

    private static Button QuickButton(string text, EventHandler handler)
    {
        Button button = Theme.ActionButton(text, "clock");
        button.AutoSize = false;
        button.Size = new Size(104, 34);
        button.Margin = new Padding(8, 5, 0, 0);
        button.Click += handler;
        return button;
    }

    private Panel BuildSalesPanel()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 10, 0);
        card.Padding = new Padding(10, 10, 10, 10);

        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = Padding.Empty;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _grid.RowTemplate.Height = 34;
        _grid.ColumnHeadersHeight = 36;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Invoice", Width = 118, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Date", Width = 176, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Customer",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 100,
            MinimumWidth = 140,
            ReadOnly = true
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cashier", Width = 90, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Items",
            Width = 62,
            ReadOnly = true,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Total",
            Width = 120,
            ReadOnly = true,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Payment", Width = 90, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", Width = 92, ReadOnly = true });
        _grid.CellPainting += GridCellPainting;
        _grid.SelectionChanged += (s, e) => LoadSaleDetail();
        card.Controls.Add(_grid);
        return card;
    }

    private Panel BuildDetailPanel()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(14, 12, 14, 12);

        Panel scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Theme.Paper,
            Padding = new Padding(4)
        };

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = true
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 270));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 210));

        _detailHeader.Dock = DockStyle.Fill;
        _detailHeader.Margin = Padding.Empty;
        layout.Controls.Add(_detailHeader, 0, 0);
        _detailMeta.Dock = DockStyle.Fill;
        _detailMeta.Margin = Padding.Empty;
        layout.Controls.Add(_detailMeta, 0, 1);
        layout.Controls.Add(BuildDetailActions(), 0, 2);
        layout.Controls.Add(BuildItemsTable(), 0, 3);
        layout.Controls.Add(BuildSummary(), 0, 4);

        scroll.Controls.Add(layout);
        card.Controls.Add(scroll);
        return card;
    }

    private FlowLayoutPanel BuildDetailActions()
    {
        FlowLayoutPanel actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        Button receipt = Theme.ActionButton("View Receipt", "receipt", true);
        receipt.AutoSize = false;
        receipt.Size = new Size(130, 34);
        receipt.Margin = new Padding(0, 0, 8, 0);
        receipt.Click += (s, e) => OpenReceipt();
        Button reprint = Theme.ActionButton("Reprint", "receipt");
        reprint.AutoSize = false;
        reprint.Size = new Size(104, 34);
        reprint.Margin = new Padding(0, 0, 8, 0);
        reprint.Click += (s, e) => OpenReceipt();
        Button refund = Theme.ActionButton("Refund", "delete");
        refund.AutoSize = false;
        refund.Size = new Size(104, 34);
        refund.Click += (s, e) => RefundSelected();
        actions.Controls.Add(receipt);
        actions.Controls.Add(reprint);
        actions.Controls.Add(refund);
        return actions;
    }

    private Panel BuildItemsTable()
    {
        Panel wrapper = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Paper, Margin = Padding.Empty };
        Theme.StyleGrid(_items);
        _items.Dock = DockStyle.Fill;
        _items.Margin = Padding.Empty;
        _items.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _items.RowTemplate.Height = 30;
        _items.ColumnHeadersHeight = 32;
        _items.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Product",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 100,
            MinimumWidth = 130
        });
        _items.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Qty",
            Width = 54,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _items.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Unit Price",
            Width = 100,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _items.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Line Total",
            Width = 110,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        wrapper.Controls.Add(_items);
        return wrapper;
    }

    private TableLayoutPanel BuildSummary()
    {
        TableLayoutPanel summary = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = new Padding(8)
        };
        summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int i = 0; i < 7; i++)
            summary.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        summary.Controls.Add(_subtotal, 0, 0);
        summary.Controls.Add(_discount, 1, 0);
        summary.Controls.Add(_vat, 0, 1);
        summary.Controls.Add(_paidVia, 1, 1);
        summary.Controls.Add(_total, 0, 2);
        summary.Controls.Add(_change, 1, 2);
        summary.Controls.Add(_cashier, 0, 3);
        _total.Font = Theme.SectionFont;
        _total.ForeColor = Theme.Success;
        return summary;
    }

    private void GridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        if (_grid.Columns[e.ColumnIndex].HeaderText != "Status") return;

        e.PaintBackground(e.CellBounds, true);
        e.Handled = true;
        Rectangle pill = new Rectangle(e.CellBounds.X + 10, e.CellBounds.Y + 7, e.CellBounds.Width - 20, 20);
        using GraphicsPath path = RoundedPath(pill, 10);
        using SolidBrush brush = new SolidBrush(Theme.Success);
        e.Graphics.FillPath(brush, path);
        TextRenderer.DrawText(e.Graphics, "Paid", Theme.TinyFont, pill, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    public void ApplyFilter()
    {
        string term = _search.Text.Trim();
        _currentSales = Database.Query(@"SELECT s.Id, s.InvoiceNo, s.SaleDate, c.Name AS Customer, s.Cashier,
                                           s.Total, s.PaymentMethod, s.SubTotal, s.Tax, s.Discount,
                                           (SELECT COUNT(*) FROM SaleItems i WHERE i.SaleId = s.Id) AS Items
                                        FROM Sales s JOIN Customers c ON c.Id = s.CustomerId
                                        WHERE date(s.SaleDate) BETWEEN @from AND @to
                                          AND (@term = '' OR s.InvoiceNo LIKE '%' || @term || '%'
                                               OR c.Name LIKE '%' || @term || '%'
                                               OR CAST(s.Total AS TEXT) LIKE '%' || @term || '%')
                                        ORDER BY s.SaleDate DESC",
            command =>
            {
                command.Parameters.AddWithValue("@from", _from.Value.Date.ToString("yyyy-MM-dd"));
                command.Parameters.AddWithValue("@to", _to.Value.Date.ToString("yyyy-MM-dd"));
                command.Parameters.AddWithValue("@term", term);
            });

        _grid.Rows.Clear();
        foreach (DataRow row in _currentSales.Rows)
        {
            int index = _grid.Rows.Add(
                ShortInvoice(row["InvoiceNo"].ToString()),
                Convert.ToDateTime(row["SaleDate"]).ToString("dd MMM yyyy, HH:mm"),
                row["Customer"].ToString(),
                row["Cashier"].ToString(),
                row["Items"].ToString(),
                Theme.Money(Convert.ToDecimal(row["Total"])),
                row["PaymentMethod"].ToString(),
                "Paid");
            _grid.Rows[index].Tag = row["Id"];
            _grid.Rows[index].Cells[0].Tag = row["InvoiceNo"].ToString();
            _grid.Rows[index].Cells[0].ToolTipText = "Invoice " + row["InvoiceNo"];
        }

        UpdateFooter();
        if (_grid.Rows.Count > 0)
            _grid.Rows[0].Selected = true;
        else
        {
            _detailHeader.Text = "No transactions in range";
            _detailMeta.Text = "Adjust the date filter or search text";
            _items.Rows.Clear();
        }
    }

    private void UpdateFooter()
    {
        int count = _currentSales.Rows.Count;
        decimal total = SumColumn("Total");
        decimal cash = SumPayment("Cash");
        decimal mpesa = SumPayment("M-Pesa");
        decimal card = SumPayment("Card");
        _footer.Text = $"Showing {count} sale(s) | Total {Theme.Money(total)} | Cash {Theme.Money(cash)} | " +
                       $"M-Pesa {Theme.Money(mpesa)} | Card {Theme.Money(card)}";
    }

    private decimal SumColumn(string column)
    {
        decimal value = 0;
        foreach (DataRow row in _currentSales.Rows)
            value += Convert.ToDecimal(row[column]);
        return value;
    }

    private decimal SumPayment(string payment)
    {
        decimal value = 0;
        foreach (DataRow row in _currentSales.Rows)
        {
            string method = row["PaymentMethod"].ToString();
            if (string.Equals(method, payment, StringComparison.OrdinalIgnoreCase) ||
                (payment == "M-Pesa" && method.IndexOf("pesa", StringComparison.OrdinalIgnoreCase) >= 0))
                value += Convert.ToDecimal(row["Total"]);
        }
        return value;
    }

    private static string ShortInvoice(string invoice)
    {
        string[] parts = (invoice ?? string.Empty).Split('-');
        if (parts.Length < 3) return invoice ?? string.Empty;
        string datePart = parts.Length >= 3 ? parts[1] : string.Empty;
        string sequence = parts.Last();
        string shortDate = datePart.Length >= 4 ? datePart.Substring(datePart.Length - 4) : datePart;
        return "INV-" + shortDate + "-" + sequence;
    }

    private void LoadSaleDetail()
    {
        if (_grid.SelectedRows.Count == 0) return;
        DataGridViewRow selected = _grid.SelectedRows[0];
        _selectedSaleId = Convert.ToInt64(selected.Tag);
        _selectedInvoice = selected.Cells[0].Tag as string ?? selected.Cells[0].ToolTipText;
        _detailHeader.Text = ShortInvoice(_selectedInvoice);
        _detailMeta.Text = selected.Cells[1].Value + "  |  " + selected.Cells[2].Value + "  |  " +
                           selected.Cells[6].Value;

        DataRow[] found = _currentSales.Select("Id = " + _selectedSaleId);
        if (found.Length > 0)
        {
            DataRow sale = found[0];
            decimal total = Convert.ToDecimal(sale["Total"]);
            _subtotal.Text = "Subtotal: " + Theme.Money(Convert.ToDecimal(sale["SubTotal"]));
            _discount.Text = "Discount: " + Theme.Money(Convert.ToDecimal(sale["Discount"]));
            _vat.Text = LocaleService.TaxLabel + ": " + Theme.Money(Convert.ToDecimal(sale["Tax"]));
            _total.Text = "Total: " + Theme.Money(total);

            List<PaymentLine> payments = PosSaleService.GetPaymentsForSale(_selectedSaleId);
            string methods = payments.Count == 1
                ? payments[0].Method
                : string.Join(" + ", payments.Select(payment => payment.Method).Distinct());
            _paidVia.Text = "Paid via: " + methods;
            _change.Text = "Change: " + Theme.Money(payments.Sum(payment => payment.Change));
            _cashier.Text = "Cashier: " + sale["Cashier"];
        }

        _items.Rows.Clear();
        DataTable lines = Database.Query(@"SELECT ProductName, Quantity, UnitPrice, LineTotal
                                           FROM SaleItems WHERE SaleId = @id ORDER BY Id",
            command => command.Parameters.AddWithValue("@id", _selectedSaleId));
        foreach (DataRow line in lines.Rows)
        {
            _items.Rows.Add(
                line["ProductName"].ToString(),
                line["Quantity"].ToString(),
                Theme.Money(Convert.ToDecimal(line["UnitPrice"])),
                Theme.Money(Convert.ToDecimal(line["LineTotal"])));
        }
    }

    private static string Prompt(string label, string defaultValue = "")
    {
        using Form form = new Form { Text = "Refund", Width = 420, Height = 160, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false };
        Label l = new Label { Text = label, Left = 12, Top = 12, Width = 380 };
        TextBox t = new TextBox { Left = 12, Top = 36, Width = 380, Text = defaultValue };
        Button ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 226, Width = 80, Top = 72 };
        Button cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 312, Width = 80, Top = 72 };
        form.Controls.AddRange(new Control[] { l, t, ok, cancel });
        form.AcceptButton = ok; form.CancelButton = cancel;
        return form.ShowDialog() == DialogResult.OK ? t.Text.Trim() : string.Empty;
    }

    private void RefundSelected()
    {
        if (_selectedSaleId <= 0) { MessageBox.Show("Select a sale first.", "Refund", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (!AppSession.IsAdmin) { MessageBox.Show("Manager/Admin approval required for refunds.", "Refund", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        using RefundForm form = new RefundForm(_selectedSaleId, _selectedInvoice ?? "");
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            MessageBox.Show("Refund completed: " + form.RefundNo, "Refund", MessageBoxButtons.OK, MessageBoxIcon.Information);
            ApplyFilter();
        }
    }

    private void OpenReceipt()
    {
        if (string.IsNullOrWhiteSpace(_selectedInvoice)) return;
        new ReceiptForm(_selectedInvoice).ShowDialog(this);
    }

    private static GraphicsPath RoundedPath(Rectangle rectangle, int radius)
    {
        int diameter = radius * 2;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
