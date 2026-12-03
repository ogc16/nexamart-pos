using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class PromotionsForm : Form
{
    private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false };
    private readonly TextBox _name = new TextBox { Width = 180, PlaceholderText = LocaleService.T("promotions.name_placeholder", "Promo name") };
    private readonly ComboBox _type = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _product = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _value = new NumericUpDown { Width = 90, DecimalPlaces = 2, Maximum = 100000, Minimum = 0 };
    private readonly NumericUpDown _minQty = new NumericUpDown { Width = 70, Maximum = 1000, Minimum = 1, Value = 1 };
    private readonly NumericUpDown _minAmount = new NumericUpDown { Width = 90, DecimalPlaces = 2, Maximum = 1000000, Minimum = 0 };
    private readonly TextBox _coupon = new TextBox { Width = 120, PlaceholderText = LocaleService.T("promotions.coupon_placeholder", "Coupon (optional)") };
    private readonly NumericUpDown _priority = new NumericUpDown { Width = 70, Maximum = 1000, Minimum = 0, Value = 0 };
    private readonly DateTimePicker _start = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
    private readonly DateTimePicker _end = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };

    public PromotionsForm()
    {
        Text = LocaleService.T("promotions.title", "Promotions");
        BackColor = Theme.Background;
        Dock = DockStyle.Fill;

        Panel top = new Panel { Dock = DockStyle.Top, Height = 190, BackColor = Color.White, Padding = new Padding(16) };
        top.Controls.Add(new Label { Text = LocaleService.T("promotions.heading", "Promotions"), Font = Theme.Sans(14F, FontStyle.Bold), AutoSize = true, Location = new Point(16, 10) });

        int y = 42;
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.name", "Name"), 16, y)); _name.Location = new Point(16, y + 18);
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.type", "Type"), 206, y)); _type.Location = new Point(206, y + 18); _type.Items.AddRange(new object[] { "PercentOff", "AmountOff" }); _type.SelectedIndex = 0;
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.product", "Product"), 336, y)); _product.Location = new Point(336, y + 18);
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.value", "Value"), 566, y)); _value.Location = new Point(566, y + 18);
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.min_qty", "Min Qty"), 666, y)); _minQty.Location = new Point(666, y + 18);
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.min_amount", "Min Amount"), 746, y)); _minAmount.Location = new Point(746, y + 18);

        int y2 = 96;
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.coupon", "Coupon"), 16, y2)); _coupon.Location = new Point(16, y2 + 18);
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.priority", "Priority"), 146, y2)); _priority.Location = new Point(146, y2 + 18);
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.start", "Start"), 226, y2)); _start.Location = new Point(226, y2 + 18);
        top.Controls.Add(MakeL(LocaleService.T("promotions.label.end", "End"), 366, y2)); _end.Location = new Point(366, y2 + 18);

        Button add = Theme.ActionButton(LocaleService.T("promotions.button.add", "Add"), "add", true); add.Location = new Point(516, y2 + 14); add.Click += (s, e) => AddPromo();
        Button toggle = Theme.ActionButton(LocaleService.T("promotions.button.toggle_active", "Toggle Active"), "save"); toggle.Location = new Point(626, y2 + 14); toggle.Click += (s, e) => Toggle();
        Button del = Theme.ActionButton(LocaleService.T("promotions.button.delete", "Delete"), "delete"); del.Location = new Point(766, y2 + 14); del.Click += (s, e) => Delete();
        top.Controls.AddRange(new Control[] { _name, _type, _product, _value, _minQty, _minAmount, _coupon, _priority, _start, _end, add, toggle, del });
        Controls.Add(top);

        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", HeaderText = LocaleService.T("promotions.grid.id", "Id"), DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.name", "Name"), DataPropertyName = "Name", Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.type", "Type"), DataPropertyName = "Type", Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.product", "Product"), DataPropertyName = "ProductName", Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.value", "Value"), DataPropertyName = "Value", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.min_qty", "MinQty"), DataPropertyName = "MinQty", Width = 60 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.min_amount", "MinAmt"), DataPropertyName = "MinAmount", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.coupon", "Coupon"), DataPropertyName = "CouponCode", Width = 100 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.priority", "Pri"), DataPropertyName = "Priority", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.start", "Start"), DataPropertyName = "StartAt", Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("promotions.grid.end", "End"), DataPropertyName = "EndAt", Width = 90 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = LocaleService.T("promotions.grid.active", "Active"), DataPropertyName = "IsActive", Width = 55 });
        Controls.Add(_grid);
        _grid.BringToFront();

        Load += (s, e) => { LoadProducts(); LoadPromos(); };
    }

    private static Label MakeL(string text, int x, int y) => new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.SmallFont };

    private void LoadProducts()
    {
        _product.Items.Clear();
        _product.Items.Add(new Product { Id = 0, Name = LocaleService.T("promotions.select_product", "(Select product)") });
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
            if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show(LocaleService.T("promotions.msg.name_required", "Name required.")); return; }
            Product product = _product.SelectedItem as Product;
            if (product == null || product.Id <= 0) { MessageBox.Show(LocaleService.T("promotions.msg.select_product", "Select a product.")); return; }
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
        catch (Exception ex) { MessageBox.Show(ex.Message, LocaleService.T("promotions.msg.error_title", "Promotion"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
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
        if (MessageBox.Show(LocaleService.T("promotions.msg.delete_confirm", "Delete promotion?"), LocaleService.T("promotions.msg.confirm_title", "Confirm"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Database.Execute("DELETE FROM Promotions WHERE Id=@id", c => c.Parameters.AddWithValue("@id", id));
        AuditService.Log("Promotion", id.ToString(), "Delete", AppSession.CashierName);
        LoadPromos();
    }
}