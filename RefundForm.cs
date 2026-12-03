using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class RefundForm : Form
{
    private readonly long _saleId;
    private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false, AllowUserToAddRows = false };
    private readonly TextBox _reason = new TextBox { Dock = DockStyle.Fill, PlaceholderText = LocaleService.T("refund.reason_placeholder", "Reason for refund (required)") };
    private readonly ComboBox _method = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont };
    private readonly Label _info = new Label { Dock = DockStyle.Top, Height = 30, Font = Theme.Sans(10F, FontStyle.Bold), ForeColor = Theme.Ink, Padding = new Padding(12, 6, 0, 0) };
    private static readonly string[] RefundMethodValues = { "Original", "Cash", "Card", "Mobile Money", "EBT/SNAP", "Store Credit" };

    public string RefundNo { get; private set; } = string.Empty;

    public RefundForm(long saleId, string invoice)
    {
        _saleId = saleId;
        Text = LocaleService.T("refund.title", "Refund / Return - ") + invoice;
        Size = new Size(900, 560);
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 460);
        BackColor = Theme.Background;

        _info.Text = string.Format(LocaleService.T("refund.info", "Select quantities to refund for {0}. Partial returns supported."), invoice);
        _method.Items.AddRange(new object[] { LocaleService.T("refund.method_original", "Original"), LocaleService.T("refund.method_cash", "Cash"), LocaleService.T("refund.method_card", "Card"), LocaleService.T("refund.method_mobile_money", "Mobile Money"), LocaleService.T("refund.method_ebt_snap", "EBT/SNAP"), LocaleService.T("refund.method_store_credit", "Store Credit") });
        _method.SelectedIndex = 0;
        Controls.Add(BuildBottom());
        Controls.Add(BuildGrid());
        Controls.Add(_info);
        LoadItems();
    }

    private Control BuildGrid()
    {
        Theme.StyleGrid(_grid);
        _grid.ReadOnly = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "SaleItemId", Visible = false });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductId", Visible = false });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Product", HeaderText = LocaleService.T("refund.col_product", "Product"), ReadOnly = true, FillWeight = 30 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Sold", HeaderText = LocaleService.T("refund.col_sold", "Sold"), ReadOnly = true, Width = 60 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Refunded", HeaderText = LocaleService.T("refund.col_refunded", "Refunded"), ReadOnly = true, Width = 75 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Available", HeaderText = LocaleService.T("refund.col_available", "Available"), ReadOnly = true, Width = 75 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "UnitAmount", HeaderText = LocaleService.T("refund.col_unit_amt", "Unit Amt"), ReadOnly = true, Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "RefundQty", HeaderText = LocaleService.T("refund.col_refund_qty", "Refund Qty"), Width = 90 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Restock", HeaderText = LocaleService.T("refund.col_restock", "Restock"), Width = 70 });
        return _grid;
    }

    private Control BuildBottom()
    {
        Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = 110, BackColor = Color.White, Padding = new Padding(12) };
        TableLayoutPanel row = new TableLayoutPanel { Dock = DockStyle.Top, Height = 56, ColumnCount = 2, RowCount = 2 };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        row.Controls.Add(new Label { Text = LocaleService.T("refund.reason_label", "Reason"), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.SmallFont }, 0, 0);
        row.Controls.Add(new Label { Text = LocaleService.T("refund.method_label", "Refund method"), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.SmallFont }, 1, 0);
        _reason.Dock = DockStyle.Fill; _method.Dock = DockStyle.Fill;
        row.Controls.Add(_reason, 0, 1);
        row.Controls.Add(_method, 1, 1);
        FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft };
        Button cancel = Theme.ActionButton(LocaleService.T("refund.cancel", "Cancel"), "delete"); cancel.Click += (s, e) => DialogResult = DialogResult.Cancel;
        Button ok = Theme.ActionButton(LocaleService.T("refund.submit", "Refund Selected"), "save", true); ok.Click += (s, e) => Submit();
        actions.Controls.Add(cancel);
        actions.Controls.Add(ok);
        bottom.Controls.Add(actions);
        bottom.Controls.Add(row);
        return bottom;
    }

    private void LoadItems()
    {
        DataTable items = Database.Query(@"SELECT Id, ProductId, ProductName, Quantity, LineTotal FROM SaleItems WHERE SaleId=@id ORDER BY Id",
            c => c.Parameters.AddWithValue("@id", _saleId));
        DataTable refunded = Database.Query(@"SELECT ri.SaleItemId, SUM(ri.Quantity) AS Qty
                                              FROM RefundItems ri JOIN Refunds r ON r.Id=ri.RefundId
                                              WHERE r.SaleId=@id GROUP BY ri.SaleItemId", c => c.Parameters.AddWithValue("@id", _saleId));
        Dictionary<long, int> refundedMap = refunded.Rows.Cast<DataRow>()
            .ToDictionary(r => Convert.ToInt64(r["SaleItemId"]), r => Convert.ToInt32(r["Qty"]));

        _grid.Rows.Clear();
        foreach (DataRow row in items.Rows)
        {
            long saleItemId = Convert.ToInt64(row["Id"]);
            int sold = Convert.ToInt32(row["Quantity"]);
            int already = refundedMap.TryGetValue(saleItemId, out int q) ? q : 0;
            int available = Math.Max(0, sold - already);
            decimal lineTotal = Convert.ToDecimal(row["LineTotal"]);
            decimal unit = sold > 0 ? lineTotal / sold : 0m;
            _grid.Rows.Add(saleItemId, Convert.ToInt32(row["ProductId"]), Convert.ToString(row["ProductName"]), sold, already, available, Theme.Money(unit), 0, true);
        }
    }

    private void Submit()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_reason.Text)) { MessageBox.Show(LocaleService.T("refund.reason_required", "Reason is required."), LocaleService.T("refund.message_title", "Refund"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            List<RefundService.RefundLineRequest> requests = new List<RefundService.RefundLineRequest>();
            foreach (DataGridViewRow row in _grid.Rows)
            {
                int qty = 0; int.TryParse(Convert.ToString(row.Cells["RefundQty"].Value), out qty);
                int available = Convert.ToInt32(row.Cells["Available"].Value);
                if (qty <= 0) continue;
                if (qty > available) { MessageBox.Show(string.Format(LocaleService.T("refund.qty_exceeds_available", "Refund qty exceeds available for {0}"), row.Cells["Product"].Value), LocaleService.T("refund.message_title", "Refund"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                requests.Add(new RefundService.RefundLineRequest
                {
                    SaleItemId = Convert.ToInt64(row.Cells["SaleItemId"].Value),
                    ProductId = Convert.ToInt32(row.Cells["ProductId"].Value),
                    Quantity = qty,
                    Restock = Convert.ToBoolean(row.Cells["Restock"].Value)
                });
            }
            string method = _method.SelectedIndex >= 0 && _method.SelectedIndex < RefundMethodValues.Length ? RefundMethodValues[_method.SelectedIndex] : "Original";
            RefundNo = RefundService.RefundItems(_saleId, requests, _reason.Text.Trim(), AppSession.CashierName, method);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocaleService.T("refund.failed_title", "Refund Failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}