using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class StockCountForm : Form
{
    private readonly DataGridView _grid = new DataGridView();
    private readonly TextBox _search = Theme.SearchBox(LocaleService.T("stockcount.search_placeholder", "Search product or SKU..."));
    private readonly Label _summary = new Label { Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };
    private List<Product> _products = new();

    public StockCountForm()
    {
        Text = LocaleService.T("stockcount.title", "Stock Count");
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        Build();
        LoadProducts();
    }

    private void Build()
    {
        TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Margin = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        Panel toolbar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 10, 16, 10), Margin = new Padding(16, 12, 16, 12) };
        TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        _search.Dock = DockStyle.Fill; _search.Margin = new Padding(0, 2, 10, 2);
        _search.TextChanged += (s, e) => LoadProducts();
        Button auto = Theme.ActionButton(LocaleService.T("stockcount.fill_system_qty", "Fill System Qty"), "restock"); auto.Dock = DockStyle.Fill; auto.AutoSize = false; auto.MinimumSize = Size.Empty; auto.Margin = new Padding(0, 2, 8, 2);
        auto.Click += (s, e) => FillSystemCounts();
        Button post = Theme.ActionButton(LocaleService.T("stockcount.post_count", "Post Count"), "save", true); post.Dock = DockStyle.Fill; post.AutoSize = false; post.MinimumSize = Size.Empty; post.Margin = new Padding(0, 2, 0, 2);
        post.Click += (s, e) => PostCount();
        t.Controls.Add(_search, 0, 0); t.Controls.Add(auto, 1, 0); t.Controls.Add(post, 2, 0);
        toolbar.Controls.Add(t);

        Panel gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(12), Margin = new Padding(16, 0, 16, 0) };
        Theme.StyleGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.RowTemplate.Height = 32; _grid.ColumnHeadersHeight = 34;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", Visible = false });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Product", HeaderText = LocaleService.T("stockcount.col_product", "Product"), ReadOnly = true, FillWeight = 30 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Sku", HeaderText = LocaleService.T("stockcount.col_sku", "SKU"), ReadOnly = true, Width = 100 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "System", HeaderText = LocaleService.T("stockcount.col_system_qty", "System Qty"), ReadOnly = true, Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Counted", HeaderText = LocaleService.T("stockcount.col_counted_qty", "Counted Qty"), Width = 100 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Variance", HeaderText = LocaleService.T("stockcount.col_variance", "Variance"), ReadOnly = true, Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.CellEndEdit += (s, e) => UpdateVariance(e.RowIndex);
        gridHost.Controls.Add(_grid);

        Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 0, 16, 0), Margin = Padding.Empty };
        footer.Controls.Add(_summary);

        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(gridHost, 0, 1);
        root.Controls.Add(footer, 0, 2);
        Controls.Add(root);
    }

    private void LoadProducts()
    {
        string q = (_search.Text ?? "").Trim();
        _products = Database.GetProducts().Where(p => string.IsNullOrWhiteSpace(q) || (p.Name?.Contains(q, StringComparison.OrdinalIgnoreCase) == true) || (p.Sku?.Contains(q, StringComparison.OrdinalIgnoreCase) == true) || (p.Barcode?.Contains(q, StringComparison.OrdinalIgnoreCase) == true)).Take(300).ToList();
        _grid.Rows.Clear();
        foreach (Product p in _products)
        {
            int i = _grid.Rows.Add(p.Id, p.Name, p.Sku, p.StockLevel, "", "");
            _grid.Rows[i].Tag = p;
        }
        _summary.Text = string.Format(LocaleService.T("stockcount.summary_loaded", "{0} product(s) loaded. Enter counted quantities and post count."), _products.Count);
    }

    private void FillSystemCounts()
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            row.Cells["Counted"].Value = row.Cells["System"].Value;
            UpdateVariance(row.Index);
        }
    }

    private void UpdateVariance(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= _grid.Rows.Count) return;
        DataGridViewRow row = _grid.Rows[rowIndex];
        if (!int.TryParse(Convert.ToString(row.Cells["System"].Value), out int sys)) return;
        if (!int.TryParse(Convert.ToString(row.Cells["Counted"].Value), out int counted)) { row.Cells["Variance"].Value = ""; return; }
        int v = counted - sys;
        row.Cells["Variance"].Value = (v > 0 ? "+" : "") + v;
        row.Cells["Variance"].Style.ForeColor = v == 0 ? Theme.Muted : v < 0 ? Theme.Danger : Theme.Success;
    }

    private void PostCount()
    {
        List<(Product p, int counted, int variance)> changes = new();
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Tag is not Product p) continue;
            if (!int.TryParse(Convert.ToString(row.Cells["Counted"].Value), out int counted)) continue;
            int variance = counted - p.StockLevel;
            if (variance != 0) changes.Add((p, counted, variance));
        }
        if (changes.Count == 0) { MessageBox.Show(LocaleService.T("stockcount.no_variances", "No variances to post. Enter counted quantities first."), LocaleService.T("stockcount.message_caption", "Stock Count"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (MessageBox.Show(string.Format(LocaleService.T("stockcount.confirm_post", "Post {0} stock adjustment(s)?"), changes.Count), LocaleService.T("stockcount.message_caption", "Stock Count"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            foreach (var (p, counted, variance) in changes)
            {
                Database.Execute("UPDATE Products SET StockLevel=@s WHERE Id=@id", c => { c.Parameters.AddWithValue("@s", counted); c.Parameters.AddWithValue("@id", p.Id); });
                Database.Execute(@"INSERT INTO StockMovements(ProductId,Change,Reason,Reference,CreatedAt) VALUES(@pid,@chg,'Stock Count',@ref,@dt)", c =>
                {
                    c.Parameters.AddWithValue("@pid", p.Id);
                    c.Parameters.AddWithValue("@chg", variance);
                    c.Parameters.AddWithValue("@ref", "COUNT-" + DateTime.Now.ToString("yyyyMMddHHmm"));
                    c.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                });
                AuditService.Log("StockCount", p.Id.ToString(), "Adjust", AppSession.CashierName, "Counted=" + counted, afterJson: $"{{\"system\":{p.StockLevel},\"counted\":{counted},\"variance\":{variance}}}");
            }
            MessageBox.Show(LocaleService.T("stockcount.posted", "Stock count posted."), LocaleService.T("stockcount.message_caption", "Stock Count"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadProducts();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, LocaleService.T("stockcount.message_caption", "Stock Count"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}