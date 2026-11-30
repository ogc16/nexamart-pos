using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class DashboardForm : Form
{
    private readonly Label _salesValue = KpiValue();
    private readonly Label _transactionsValue = KpiValue();
    private readonly Label _stockValue = KpiValue();
    private readonly Label _lowStockValue = KpiValue();
    private readonly WeeklyChart _chart = new WeeklyChart();
    private readonly ListView _recent = Theme.CreateListView();

    public DashboardForm()
    {
        Text = "Dashboard";
        BackColor = Theme.Background;
        Font = Theme.BodyFont;
        BuildInterface();
        LoadData();
    }

    private static Label KpiValue()
    {
        return new Label
        {
            Text = "0",
            Font = Theme.NumberFont,
            ForeColor = Theme.Ink,
            AutoSize = true
        };
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        TableLayoutPanel kpis = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        for (int i = 0; i < 4; i++)
            kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        kpis.Controls.Add(KpiCard("Sales today", "Revenue booked", "sale", Theme.Accent, _salesValue), 0, 0);
        kpis.Controls.Add(KpiCard("Transactions", "Completed sales", "receipt", Theme.Primary, _transactionsValue), 1, 0);
        kpis.Controls.Add(KpiCard("In stock", "Active lines", "product", Theme.Success, _stockValue), 2, 0);
        kpis.Controls.Add(KpiCard("Low stock", "At or below reorder", "restock", Theme.Warning, _lowStockValue), 3, 0);
        root.Controls.Add(kpis, 0, 0);

        TableLayoutPanel body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = new Padding(0, 14, 0, 0)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

        body.Controls.Add(BuildChartCard(), 0, 0);
        body.Controls.Add(BuildRecentCard(), 1, 0);
        root.Controls.Add(body, 0, 1);

        Controls.Add(root);
    }

    private static Panel KpiCard(string title, string hint, string iconKey, Color accent, Label value)
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 12, 0);
        card.Padding = new Padding(16);

        card.Controls.Add(new PictureBox
        {
            Image = Theme.Icon(iconKey, 30),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(30, 30),
            Location = new Point(16, 16)
        });
        card.Controls.Add(new Label
        {
            Text = title.ToUpperInvariant(),
            Font = Theme.SectionFont,
            ForeColor = accent,
            Location = new Point(56, 17),
            AutoSize = true
        });
        card.Controls.Add(new Label
        {
            Text = hint,
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            Location = new Point(56, 34),
            AutoSize = true
        });
        value.Location = new Point(16, 58);
        card.Controls.Add(value);

        return card;
    }

    private Panel BuildChartCard()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 14, 0);

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(Theme.SectionLabel("Sales rhythm"), 0, 0);
        Label heading = Theme.Heading("Last seven days");
        heading.Font = new Font("Constantia", 16F, FontStyle.Bold);
        layout.Controls.Add(heading, 0, 1);

        _chart.Dock = DockStyle.Fill;
        _chart.Margin = new Padding(0, 8, 0, 0);
        layout.Controls.Add(_chart, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Panel BuildRecentCard()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = Padding.Empty;

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(Theme.SectionLabel("Recent activity"), 0, 0);
        Label heading = Theme.Heading("Latest transactions");
        heading.Font = new Font("Constantia", 16F, FontStyle.Bold);
        layout.Controls.Add(heading, 0, 1);

        _recent.Dock = DockStyle.Fill;
        _recent.Margin = new Padding(0, 8, 0, 0);
        _recent.MultiSelect = false;
        _recent.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _recent.Columns.Add("Invoice", 120);
        _recent.Columns.Add("Customer", 140);
        _recent.Columns.Add("Total", 100, HorizontalAlignment.Right);
        _recent.Columns.Add("Time", 60);
        _recent.Resize += (s, e) => ResizeRecentColumns();
        layout.Controls.Add(_recent, 0, 2);

        card.Controls.Add(layout);
        return card;
    }

    private void ResizeRecentColumns()
    {
        if (_recent.Columns.Count < 4 || _recent.ClientSize.Width <= 0) return;
        int width = _recent.ClientSize.Width - 4;
        _recent.Columns[0].Width = (int)(width * 0.27);
        _recent.Columns[1].Width = (int)(width * 0.31);
        _recent.Columns[2].Width = (int)(width * 0.24);
        _recent.Columns[3].Width = Math.Max(52, width - _recent.Columns[0].Width - _recent.Columns[1].Width - _recent.Columns[2].Width);
    }

    private void LoadData()
    {
        decimal today = Convert.ToDecimal(Database.Scalar(
            "SELECT IFNULL(SUM(Total), 0) FROM Sales WHERE date(SaleDate) = date('now', 'localtime')"));
        long transactions = Convert.ToInt64(Database.Scalar(
            "SELECT COUNT(*) FROM Sales WHERE date(SaleDate) = date('now', 'localtime')"));
        long inStock = Convert.ToInt64(Database.Scalar("SELECT COUNT(*) FROM Products WHERE StockLevel > 0"));
        long lowStock = Convert.ToInt64(Database.Scalar("SELECT COUNT(*) FROM Products WHERE StockLevel <= ReorderLevel"));

        _salesValue.Text = "KSh " + today.ToString("N0");
        _transactionsValue.Text = transactions.ToString();
        _stockValue.Text = inStock.ToString();
        _lowStockValue.Text = lowStock.ToString();
        _lowStockValue.ForeColor = lowStock > 0 ? Theme.Warning : Theme.Ink;

        DataTable data = Database.Query(@"SELECT date(SaleDate) AS Day, SUM(Total) AS Total
                                          FROM Sales WHERE SaleDate >= @from
                                          GROUP BY date(SaleDate) ORDER BY Day",
            command => command.Parameters.AddWithValue("@from", DateTime.Today.AddDays(-6).ToString("yyyy-MM-dd")));

        Dictionary<string, decimal> totals = new Dictionary<string, decimal>();
        foreach (DataRow row in data.Rows)
            totals[Convert.ToString(row["Day"])] = Convert.ToDecimal(row["Total"]);
        _chart.SetData(totals);

        FillRecent();
    }

    private void FillRecent()
    {
        _recent.Items.Clear();
        DataTable table = Database.Query(@"SELECT s.InvoiceNo, c.Name AS Customer, s.Total, s.SaleDate, s.PaymentMethod
                                           FROM Sales s JOIN Customers c ON c.Id = s.CustomerId
                                           ORDER BY s.SaleDate DESC LIMIT 8");
        foreach (DataRow row in table.Rows)
        {
            ListViewItem item = new ListViewItem(row["InvoiceNo"].ToString(), "sale");
            item.SubItems.Add(row["Customer"].ToString());
            item.SubItems.Add(Theme.Money(Convert.ToDecimal(row["Total"])));
            item.SubItems.Add(Convert.ToDateTime(row["SaleDate"]).ToString("HH:mm"));
            item.ToolTipText = row["PaymentMethod"].ToString();
            _recent.Items.Add(item);
        }
        _recent.ShowItemToolTips = true;
    }

    private sealed class WeeklyChart : Control
    {
        private Dictionary<string, decimal> _totals = new Dictionary<string, decimal>();

        public WeeklyChart()
        {
            DoubleBuffered = true;
            BackColor = Theme.Paper;
            Margin = Padding.Empty;
        }

        public void SetData(Dictionary<string, decimal> totals)
        {
            _totals = totals ?? new Dictionary<string, decimal>();
            Invalidate();
        }

        private static decimal NiceStep(decimal raw)
        {
            if (raw <= 0) return 100m;
            double magnitude = Math.Pow(10, Math.Floor(Math.Log10((double)raw)));
            double normalized = (double)raw / magnitude;
            double nice = normalized <= 1 ? 1
                : normalized <= 2 ? 2
                : normalized <= 2.5 ? 2.5
                : normalized <= 5 ? 5
                : 10;
            return (decimal)(nice * magnitude);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 120 || Height < 100) return;

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int left = 46;
            int right = Width - 8;
            int top = 14;
            int bottom = Height - 26;
            if (bottom <= top) return;

            decimal dataMaximum = Math.Max(1, _totals.Values.DefaultIfEmpty(0).Max());
            decimal step = NiceStep(dataMaximum / 4m);
            decimal maximum = step * 4m;
            using Font small = new Font("Segoe UI", 8F);
            using Pen grid = new Pen(Theme.Border) { DashStyle = DashStyle.Dot };
            using SolidBrush muted = new SolidBrush(Theme.Muted);
            using SolidBrush ink = new SolidBrush(Theme.Ink);
            using SolidBrush bar = new SolidBrush(Theme.Accent);
            using SolidBrush todayBar = new SolidBrush(Theme.Primary);
            StringFormat centre = new StringFormat { Alignment = StringAlignment.Center };
            StringFormat rightFormat = new StringFormat { Alignment = StringAlignment.Far };

            for (int i = 0; i <= 4; i++)
            {
                int y = top + (bottom - top) * i / 4;
                graphics.DrawLine(grid, left, y, right, y);
                decimal tick = maximum - step * i;
                string label = tick >= 1000
                    ? (tick / 1000m).ToString("0.#") + "k"
                    : tick.ToString("0");
                graphics.DrawString(label, small, muted, new RectangleF(0, y - 7, left - 10, 16), rightFormat);
            }

            double slot = (right - left) / 7.0;
            double barWidth = Math.Max(8, slot * 0.54);
            for (int i = 0; i < 7; i++)
            {
                DateTime day = DateTime.Today.AddDays(-6 + i);
                decimal value = _totals.TryGetValue(day.ToString("yyyy-MM-dd"), out decimal found) ? found : 0;
                double barHeight = (bottom - top) * (double)(value / maximum);
                float x = (float)(left + i * slot + (slot - barWidth) / 2);
                float y = (float)(bottom - barHeight);

                graphics.FillRectangle(day.Date == DateTime.Today ? todayBar : bar, x, y, (float)barWidth, (float)Math.Max(barHeight, 1));
                graphics.DrawString(day.ToString("ddd"), small, muted,
                    new RectangleF((float)(left + i * slot), bottom + 8, (float)slot, 16), centre);
                if (value > 0)
                    graphics.DrawString(value.ToString("N0"), small, ink,
                        new RectangleF((float)(left + i * slot - 8), Math.Max(top, y - 16), (float)slot + 16, 14), centre);
            }
        }
    }
}
