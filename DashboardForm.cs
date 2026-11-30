using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class DashboardForm : Form
{
    public DashboardForm()
    {
        Text = "Dashboard";
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        BuildInterface();
        LoadData();
    }

    private void BuildInterface()
    {
        Panel header = new Panel { Dock = DockStyle.Top, Height = 108, Padding = new Padding(26, 18, 20, 12) };
        header.Paint += (sender, e) =>
        {
            using LinearGradientBrush brush = new LinearGradientBrush(
                header.ClientRectangle, Theme.PrimaryDark, Theme.Primary, LinearGradientMode.Horizontal);
            e.Graphics.FillRectangle(brush, header.ClientRectangle);
        };

        Label title = new Label
        {
            Text = "Welcome back, Admin",
            Font = new Font("Segoe UI", 20F, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(26, 16),
            AutoSize = true
        };
        Label subtitle = new Label
        {
            Text = "A live overview of today's retail transactions and stock health",
            Font = Theme.UiFont,
            ForeColor = Color.FromArgb(205, 228, 245),
            Location = new Point(26, 55),
            AutoSize = true
        };
        header.Controls.AddRange(new Control[] { title, subtitle });
        Controls.Add(header);

        Panel content = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(24, 20, 24, 20) };

        FlowLayoutPanel kpis = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 118,
            AutoScroll = true,
            WrapContents = false
        };
        kpis.Controls.Add(KpiCard("Sales today", "KSh 0", Theme.Accent, "sale"));
        kpis.Controls.Add(KpiCard("Transactions today", "0", Theme.Primary, "receipt"));
        kpis.Controls.Add(KpiCard("Products in stock", "0", Theme.Success, "product"));
        kpis.Controls.Add(KpiCard("Low stock alerts", "0", Theme.Warning, "restock"));
        content.Controls.Add(kpis);

        TableLayoutPanel lower = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 8, 0, 0)
        };
        lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

        Panel chartHost = Theme.CardPanel();
        chartHost.Dock = DockStyle.Fill;
        Label chartTitle = Theme.Heading("Sales - Last 7 Days");
        chartTitle.Location = new Point(16, 14);
        PictureBox chart = new PictureBox
        {
            Location = new Point(16, 50),
            Size = new Size(720, 260),
            SizeMode = PictureBoxSizeMode.Zoom
        };
        chartHost.Controls.AddRange(new Control[] { chartTitle, chart });

        Panel recentHost = Theme.CardPanel();
        recentHost.Dock = DockStyle.Fill;
        Label recentTitle = Theme.Heading("Recent Transactions");
        recentTitle.Location = new Point(16, 14);
        ListView recent = Theme.CreateListView();
        recent.Location = new Point(16, 50);
        recent.Size = new Size(450, 260);
        recent.Columns.Add("Invoice", 128);
        recent.Columns.Add("Customer", 130);
        recent.Columns.Add("Total", 100, HorizontalAlignment.Right);
        recent.Columns.Add("Time", 100);
        recentHost.Controls.AddRange(new Control[] { recentTitle, recent });

        Panel shortcuts = new Panel { Location = new Point(16, 326), Size = new Size(450, 46) };
        Button newSale = Theme.ActionButton("New Sale", "sale", true);
        newSale.Location = new Point(0, 4);
        newSale.Click += (s, e) => ((MainForm)MdiParent).OpenChild<POSForm>();
        Button products = Theme.ActionButton("Products", "product");
        products.Location = new Point(120, 4);
        products.Click += (s, e) => ((MainForm)MdiParent).OpenChild<ProductsForm>();
        Button reports = Theme.ActionButton("Reports", "report");
        reports.Location = new Point(240, 4);
        reports.Click += (s, e) => ((MainForm)MdiParent).OpenChild<ReportsForm>();
        shortcuts.Controls.AddRange(new Control[] { newSale, products, reports });
        recentHost.Controls.Add(shortcuts);

        lower.Controls.Add(chartHost, 0, 0);
        lower.Controls.Add(recentHost, 1, 0);
        content.Controls.Add(lower);
        Controls.Add(content);

        Load += (s, e) =>
        {
            chart.Image = BuildWeeklyChart();
            FillRecent(recent);
        };
    }

    private static Panel KpiCard(string title, string value, Color accent, string iconKey)
    {
        Panel card = new Panel
        {
            Size = new Size(232, 102),
            BackColor = Color.White,
            Margin = new Padding(0, 0, 14, 0)
        };
        card.Paint += (sender, e) =>
        {
            using Pen pen = new Pen(Theme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            using SolidBrush marker = new SolidBrush(accent);
            e.Graphics.FillRectangle(marker, 0, 0, 5, card.Height);
        };

        PictureBox icon = new PictureBox
        {
            Image = Theme.Icon(iconKey, 32),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(36, 36),
            Location = new Point(16, 16)
        };
        Label number = new Label
        {
            Name = "value",
            Text = value,
            Font = Theme.NumberFont,
            ForeColor = accent,
            Location = new Point(62, 12),
            AutoSize = true
        };
        Label caption = new Label
        {
            Text = title,
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            Location = new Point(62, 62),
            AutoSize = true
        };
        card.Controls.AddRange(new Control[] { icon, number, caption });
        return card;
    }

    private void LoadData()
    {
        decimal today = Convert.ToDecimal(Database.Scalar(
            "SELECT IFNULL(SUM(Total), 0) FROM Sales WHERE date(SaleDate) = date('now', 'localtime')"));
        long transactions = Convert.ToInt64(Database.Scalar(
            "SELECT COUNT(*) FROM Sales WHERE date(SaleDate) = date('now', 'localtime')"));
        long inStock = Convert.ToInt64(Database.Scalar("SELECT COUNT(*) FROM Products WHERE StockLevel > 0"));
        long lowStock = Convert.ToInt64(Database.Scalar("SELECT COUNT(*) FROM Products WHERE StockLevel <= ReorderLevel"));

        FlowLayoutPanel kpis = Controls.OfType<Panel>()
            .SelectMany(p => p.Controls.OfType<FlowLayoutPanel>())
            .First();

        SetCardValue(kpis, 0, Theme.Money(today).Replace(".00", ""));
        SetCardValue(kpis, 1, transactions.ToString());
        SetCardValue(kpis, 2, inStock.ToString());
        SetCardValue(kpis, 3, lowStock.ToString());
    }

    private static void SetCardValue(FlowLayoutPanel row, int index, string value)
    {
        Label label = row.Controls[index].Controls["value"] as Label;
        if (label != null) label.Text = value;
    }

    private static void FillRecent(ListView list)
    {
        DataTable table = Database.Query(@"SELECT s.InvoiceNo, c.Name AS Customer, s.Total, s.SaleDate, s.PaymentMethod
                                           FROM Sales s JOIN Customers c ON c.Id = s.CustomerId
                                           ORDER BY s.SaleDate DESC LIMIT 8");
        foreach (DataRow row in table.Rows)
        {
            ListViewItem item = new ListViewItem(row["InvoiceNo"].ToString(), "sale");
            item.SubItems.Add(row["Customer"].ToString());
            item.SubItems.Add(Theme.Money(Convert.ToDecimal(row["Total"])));
            item.SubItems.Add(Convert.ToDateTime(row["SaleDate"]).ToString("HH:mm"));
            item.SubItems.Add(row["PaymentMethod"].ToString());
            list.Items.Add(item);
        }
    }

    private static Bitmap BuildWeeklyChart()
    {
        const int width = 720;
        const int height = 260;
        Bitmap bitmap = new Bitmap(width, height);

        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            DataTable data = Database.Query(@"SELECT date(SaleDate) AS Day, SUM(Total) AS Total
                                              FROM Sales WHERE SaleDate >= @from
                                              GROUP BY date(SaleDate) ORDER BY Day",
                command => command.Parameters.AddWithValue("@from", DateTime.Today.AddDays(-6).ToString("yyyy-MM-dd")));

            System.Collections.Generic.Dictionary<string, decimal> totals = new System.Collections.Generic.Dictionary<string, decimal>();
            foreach (DataRow row in data.Rows)
                totals[Convert.ToString(row["Day"])] = Convert.ToDecimal(row["Total"]);

            decimal maximum = Math.Max(1000, totals.Values.DefaultIfEmpty(0).Max());
            int top = 20;
            int bottom = height - 36;
            int left = 58;
            int right = width - 12;

            using Font small = new Font("Segoe UI", 8F);
            using Pen gridPen = new Pen(Color.FromArgb(234, 239, 245));
            using SolidBrush mutedBrush = new SolidBrush(Theme.Muted);
            using SolidBrush primaryBrush = new SolidBrush(Theme.Primary);
            StringFormat centre = new StringFormat { Alignment = StringAlignment.Center };

            for (int i = 0; i <= 4; i++)
            {
                int y = top + (bottom - top) * i / 4;
                graphics.DrawLine(gridPen, left, y, right, y);
                graphics.DrawString(((maximum * (4 - i) / 4) / 1000).ToString("0") + "k",
                    small, mutedBrush, new RectangleF(4, y - 7, 48, 16));
            }

            double slot = (right - left) / 7.0;
            double barWidth = slot * 0.55;
            for (int i = 0; i < 7; i++)
            {
                DateTime day = DateTime.Today.AddDays(-6 + i);
                decimal value = totals.ContainsKey(day.ToString("yyyy-MM-dd")) ? totals[day.ToString("yyyy-MM-dd")] : 0;
                double barHeight = (bottom - top) * (double)(value / maximum);
                float x = (float)(left + i * slot + (slot - barWidth) / 2);
                float y = (float)(bottom - barHeight);

                using LinearGradientBrush brush = new LinearGradientBrush(
                    new RectangleF(x, y, (float)barWidth, (float)barHeight),
                    Theme.Accent, Theme.Primary, LinearGradientMode.Vertical);
                graphics.FillRectangle(brush, x, y, (float)barWidth, (float)Math.Max(barHeight, 1));

                graphics.DrawString(day.ToString("ddd"), small, mutedBrush,
                    new RectangleF((float)(left + i * slot), bottom + 8, (float)slot, 16), centre);
                if (value > 0)
                {
                    graphics.DrawString(value.ToString("N0"), small, primaryBrush,
                        new RectangleF((float)(left + i * slot - 12), y - 16, (float)slot + 24, 14), centre);
                }
            }
        }

        return bitmap;
    }
}
