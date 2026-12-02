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

    public PromotionsForm()
    {
        Text = "Promotions";
        BackColor = Theme.Background;
        Dock = DockStyle.Fill;

        Panel top = new Panel { Dock = DockStyle.Top, Height = 150, BackColor = Color.White, Padding = new Padding(16) };
        top.Controls.Add(new Label { Text = "Promotions (P3 foundation)", Font = Theme.Sans(14F, FontStyle.Bold), AutoSize = true, Location = new Point(16, 12) });
        int y = 48;
        top.Controls.Add(MakeL("Name", 16, y)); _name.Location = new Point(16, y + 18);
        top.Controls.Add(MakeL("Type", 206, y)); _type.Location = new Point(206, y + 18); _type.Items.AddRange(new object[] { "PercentOff", "AmountOff" }); _type.SelectedIndex = 0;
        top.Controls.Add(MakeL("Product", 336, y)); _product.Location = new Point(336, y + 18);
        top.Controls.Add(MakeL("Value", 566, y)); _value.Location = new Point(566, y + 18);
        top.Controls.Add(MakeL("Min Qty", 666, y)); _minQty.Location = new Point(666, y + 18);
        Button add = Theme.ActionButton("Add", "add", true); add.Location = new Point(746, y + 14); add.Click += (s, e) => AddPromo();
        Button toggle = Theme.ActionButton("Toggle Active", "save"); toggle.Location = new Point(16, 104); toggle.Click += (s, e) => Toggle();
        Button del = Theme.ActionButton("Delete", "delete"); del.Location = new Point(150, 104); del.Click += (s, e) => Delete();
        top.Controls.AddRange(new Control[] { _name, _type, _product, _value, _minQty, add, toggle, del });
        Controls.Add(top);

        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 220 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Type", DataPropertyName = "Type", Width = 100 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Product", DataPropertyName = "ProductName", Width = 220 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Value", DataPropertyName = "Value", Width = 80 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "MinQty", DataPropertyName = "MinQty", Width = 70 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Active", DataPropertyName = "IsActive", Width = 60 });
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
        DataTable table = Database.Query(@"SELECT pr.Id, pr.Name, pr.Type, IFNULL(p.Name,'') AS ProductName, pr.Value, pr.MinQty, pr.IsActive
                                           FROM Promotions pr LEFT JOIN Products p ON p.Id=pr.TargetId ORDER BY pr.Id DESC");
        _grid.DataSource = table;
    }

    private void AddPromo()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show("Name required."); return; }
            Product product = _product.SelectedItem as Product;
            if (product == null || product.Id <= 0) { MessageBox.Show("Select a product."); return; }
            Database.Execute(@"INSERT INTO Promotions(Name,Type,TargetType,TargetId,Value,MinQty,IsActive) VALUES(@n,@t,'Product',@tid,@v,@q,1)", c =>
            {
                c.Parameters.AddWithValue("@n", _name.Text.Trim());
                c.Parameters.AddWithValue("@t", _type.SelectedItem?.ToString() ?? "PercentOff");
                c.Parameters.AddWithValue("@tid", product.Id);
                c.Parameters.AddWithValue("@v", _value.Value);
                c.Parameters.AddWithValue("@q", (int)_minQty.Value);
            });
            AuditService.Log("Promotion", _name.Text.Trim(), "Create", AppSession.CashierName);
            _name.Clear(); _value.Value = 0; _minQty.Value = 1; LoadPromos();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Promotion", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private int SelectedId()
    {
        if (_grid.CurrentRow?.Cells["Id"].Value == null) return 0;
        return Convert.ToInt32(_grid.CurrentRow.Cells["Id"].Value);
    }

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