using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class PromotionsForm : Form
{
    private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false };
    private readonly TextBox _name = new TextBox { Width = 180, PlaceholderText = "Promo name" };
    private readonly ComboBox _type = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _product = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _value = new NumericUpDown { Width = 90, DecimalPlaces = 2, Maximum = 100000, Minimum = 0 };
    private readonly NumericUpDown _minQty = new NumericUpDown { Width = 70, Maximum = 1000, Minimum = 1, Value = 1 };
    private readonly NumericUpDown _minAmount = new NumericUpDown { Width = 90, DecimalPlaces = 2, Maximum = 1000000, Minimum = 0 };
    private readonly TextBox _coupon = new TextBox { Width = 120, PlaceholderText = "Coupon (optional)" };
    private readonly NumericUpDown _priority = new NumericUpDown { Width = 70, Maximum = 1000, Minimum = 0, Value = 0 };
    private readonly DateTimePicker _start = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
    private readonly DateTimePicker _end = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };

    public PromotionsForm()
    {
        Text = "Promotions";
        BackColor = Theme.Background;
        Dock = DockStyle.Fill;

        Panel top = new Panel { Dock = DockStyle.Top, Height = 190, BackColor = Color.White, Padding = new Padding(16) };
        top.Controls.Add(new Label { Text = "Promotions", Font = Theme.Sans(14F, FontStyle.Bold), AutoSize = true, Location = new Point(16, 10) });

        int y = 42;
        top.Controls.Add(MakeL("Name", 16, y)); _name.Location = new Point(16, y + 18);
        top.Controls.Add(MakeL("Type", 206, y)); _type.Location = new Point(206, y + 18); _type.Items.AddRange(new object[] { "PercentOff", "AmountOff" }); _type.SelectedIndex = 0;
        top.Controls.Add(MakeL("Product", 336, y)); _product.Location = new Point(336, y + 18);
        top.Controls.Add(MakeL("Value", 566, y)); _value.Location = new Point(566, y + 18);
        top.Controls.Add(MakeL("Min Qty", 666, y)); _minQty.Location = new Point(666, y + 18);
        top.Controls.Add(MakeL("Min Amount", 746, y)); _minAmount.Location = new Point(746, y + 18);

        int y2 = 96;
        top.Controls.Add(MakeL("Coupon", 16, y2)); _coupon.Location = new Point(16, y2 + 18);
        top.Controls.Add(MakeL("Priority", 146, y2)); _priority.Location = new Point(146, y2 + 18);
        top.Controls.Add(MakeL("Start", 226, y2)); _start.Location = new Point(226, y2 + 18);
        top.Controls.Add(MakeL("End", 366, y2)); _end.Location = new Point(366, y2 + 18);

        Button add = Theme.ActionButton("Add", "add", true); add.Location = new Point(516, y2 + 14); add.Click += (s, e) => AddPromo();
        Button toggle = Theme.ActionButton("Toggle Active", "save"); toggle.Location = new Point(626, y2 + 14); toggle.Click += (s, e) => Toggle();
        Button del = Theme.ActionButton("Delete", "delete"); del.Location = new Point(766, y2 + 14); del.Click += (s, e) => Delete();
        top.Controls.AddRange(new Control[] { _name, _type, _product, _value, _minQty, _minAmount, _coupon, _priority, _start, _end, add, toggle, del });
        Controls.Add(top);

        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "Id", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Type", DataPropertyName = "Type", Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Product", DataPropertyName = "ProductName", Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Value", DataPropertyName = "Value", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "MinQty", DataPropertyName = "MinQty", Width = 60 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "MinAmt", DataPropertyName = "MinAmount", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Coupon", DataPropertyName = "CouponCode", Width = 100 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pri", DataPropertyName = "Priority", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Start", DataPropertyName = "StartAt", Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "End", DataPropertyName = "EndAt", Width = 90 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Active", DataPropertyName = "IsActive", Width = 55 });
        Controls.Add(_grid);
        _grid.BringToFront();

        Load += (s, e) => { LoadProducts(); LoadPromos(); };
    }

    private static Label MakeL(string text, int x, int y) => new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.SmallFont };

    private void LoadProducts()
    {
        _product.Items.Clear();
        _product.Items.Add(new Product { Id = 0, Name = "(Select product)" });
        foreach (Product p in Database.GetProducts()) _product.Items.Add(p);
        _product.DisplayMember = "Name";
        if (_product.Items.Count > 0) _product.SelectedIndex = 0;
    }

    private void LoadPromos()
    {
        DataTable table = Database.Query(@"SELECT pr.Id, pr.Name, pr.Type, IFNULL(p.Name,'') AS ProductName, pr.Value, pr.MinQty,
                                                  IFNULL(pr.MinAmount,0) AS MinAmount, IFNULL(pr.CouponCode,'') AS CouponCode, IFNULL(pr.Priority,0) AS Priority,
                                                  IFNULL(pr.StartAt,'') AS StartAt, IFNULL(pr.EndAt,'') AS EndAt, pr.IsActive
                                           FROM Promotions pr LEFT JOIN Products p ON p.Id=pr.TargetId ORDER BY pr.Priority DESC, pr.Id DESC");
        _grid.DataSource = table;
    }

    private void AddPromo()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show("Name required."); return; }
            Product product = _product.SelectedItem as Product;
            if (product == null || product.Id <= 0) { MessageBox.Show("Select a product."); return; }
            string start = _start.Checked ? _start.Value.ToString("yyyy-MM-dd 00:00:00") : "";
            string end = _end.Checked ? _end.Value.ToString("yyyy-MM-dd 23:59:59") : "";
            Database.Execute(@"INSERT INTO Promotions(Name,Type,TargetType,TargetId,Value,MinQty,MinAmount,CouponCode,Priority,StartAt,EndAt,IsActive)
                               VALUES(@n,@t,'Product',@tid,@v,@q,@ma,@c,@p,@s,@e,1)", c =>
            {
                c.Parameters.AddWithValue("@n", _name.Text.Trim());
                c.Parameters.AddWithValue("@t", _type.SelectedItem?.ToString() ?? "PercentOff");
                c.Parameters.AddWithValue("@tid", product.Id);
                c.Parameters.AddWithValue("@v", _value.Value);
                c.Parameters.AddWithValue("@q", (int)_minQty.Value);
                c.Parameters.AddWithValue("@ma", _minAmount.Value);
                c.Parameters.AddWithValue("@c", (_coupon.Text ?? "").Trim().ToUpperInvariant());
                c.Parameters.AddWithValue("@p", (int)_priority.Value);
                c.Parameters.AddWithValue("@s", start);
                c.Parameters.AddWithValue("@e", end);
            });
            AuditService.Log("Promotion", _name.Text.Trim(), "Create", AppSession.CashierName);
            _name.Clear(); _value.Value = 0; _minQty.Value = 1; _minAmount.Value = 0; _coupon.Clear(); _priority.Value = 0; _start.Checked = false; _end.Checked = false;
            LoadPromos();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Promotion", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private int SelectedId() => _grid.CurrentRow?.Cells["Id"].Value == null ? 0 : Convert.ToInt32(_grid.CurrentRow.Cells["Id"].Value);

    private void Toggle()
    {
        int id = SelectedId(); if (id <= 0) return;
        Database.Execute("UPDATE Promotions SET IsActive = CASE WHEN IsActive=1 THEN 0 ELSE 1 END WHERE Id=@id", c => c.Parameters.AddWithValue("@id", id));
        AuditService.Log("Promotion", id.ToString(), "Toggle", AppSession.CashierName);
        LoadPromos();
    }

    private void Delete()
    {
        int id = SelectedId(); if (id <= 0) return;
        if (MessageBox.Show("Delete promotion?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Database.Execute("DELETE FROM Promotions WHERE Id=@id", c => c.Parameters.AddWithValue("@id", id));
        AuditService.Log("Promotion", id.ToString(), "Delete", AppSession.CashierName);
        LoadPromos();
    }
}