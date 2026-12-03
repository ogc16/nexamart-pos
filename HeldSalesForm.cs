using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class HeldSalesForm : Form
{
    private DataGridView _grid;
    private Label _footer;

    public event Action<HeldSaleResume> OnResume;

    public HeldSalesForm()
    {
        Text = LocaleService.T("held.title", "Held Sales");
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        ClientSize = new Size(720, 420);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        MaximizeBox = true;
        BuildInterface();
        LoadHeldSales();
    }

    private void BuildInterface()
    {
        _grid = new DataGridView();
        _grid.Dock = DockStyle.Fill;
        Theme.StyleGrid(_grid);
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowTemplate.Height = 38;
        _grid.ColumnHeadersHeight = 34;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Held", HeaderText = LocaleService.T("held.column.held", "Held"), Width = 130 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("held.column.customer", "Customer"), Width = 140 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("held.column.cashier", "Cashier"), Width = 110 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("held.column.items", "Items"), Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("held.column.total", "Total"), Width = 110, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = LocaleService.T("held.column.heldAt", "Held At"), Width = 140 });
        Controls.Add(_grid);

        _footer = Theme.Caption(LocaleService.T("held.footer.noHeldSales", "No held sales"));
        _footer.Dock = DockStyle.Bottom;
        _footer.Height = 30;
        _footer.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(_footer);

        Button resume = Theme.ActionButton(LocaleService.T("held.action.resume", "Resume Held Sale"), "add", true);
        resume.Location = new Point(14, 8);
        resume.Click += ResumeSelected;

        Button delete = Theme.ActionButton(LocaleService.T("held.action.delete", "Delete"), "delete");
        delete.Location = new Point(300, 8);
        delete.Click += DeleteSelected;

        Panel actions = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.White, Padding = new Padding(14, 8, 14, 8) };
        actions.Controls.Add(resume);
        actions.Controls.Add(delete);
        Controls.Add(actions);
    }

    private void LoadHeldSales()
    {
        List<HeldSaleSummary> held = HeldSaleService.List();
        _grid.Rows.Clear();
        foreach (HeldSaleSummary sale in held)
        {
            _grid.Rows.Add(
                sale.Reference,
                sale.CustomerName,
                sale.Cashier,
                string.Format(LocaleService.T("held.lines", "{0} line(s)"), sale.ItemCount),
                Theme.Money(sale.Total),
                LocaleService.FormatDateTime(sale.HeldAt));
        }
        _footer.Text = string.Format(LocaleService.T("held.footer.summary", "{0} held sale(s) - stock is reserved when the sale is completed"), held.Count);
    }

    private void ResumeSelected(object sender, EventArgs e)
    {
        if (_grid.CurrentRow == null) return;
        long id = Convert.ToInt64(_grid.Rows[_grid.CurrentRow.Index].Cells["Held"].Value);
        HeldSaleResume resume = HeldSaleService.Resume(id);
        OnResume(resume);
        DialogResult = DialogResult.OK;
        Close();
    }

    private void DeleteSelected(object sender, EventArgs e)
    {
        if (_grid.CurrentRow == null) return;
        long id = Convert.ToInt64(_grid.Rows[_grid.CurrentRow.Index].Cells["Held"].Value);
        HeldSaleService.Delete(id);
        LoadHeldSales();
    }
}

