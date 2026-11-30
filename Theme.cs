using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NexaMartPOS;

public static class Theme
{
    public static readonly Color Primary = Color.FromArgb(17, 62, 112);
    public static readonly Color PrimaryDark = Color.FromArgb(11, 42, 76);
    public static readonly Color Accent = Color.FromArgb(0, 145, 145);
    public static readonly Color Background = Color.FromArgb(243, 246, 250);
    public static readonly Color Card = Color.White;
    public static readonly Color Text = Color.FromArgb(31, 41, 55);
    public static readonly Color Muted = Color.FromArgb(107, 114, 128);
    public static readonly Color Border = Color.FromArgb(219, 226, 234);
    public static readonly Color Success = Color.FromArgb(22, 128, 72);
    public static readonly Color Danger = Color.FromArgb(190, 45, 45);
    public static readonly Color Warning = Color.FromArgb(205, 115, 15);
    public static readonly Color SurfaceTint = Color.FromArgb(244, 249, 253);
    public static readonly Color PrimarySoft = Color.FromArgb(225, 239, 250);
    public static readonly Color SuccessSoft = Color.FromArgb(226, 246, 235);

    public static readonly Font UiFont = new Font("Segoe UI", 9F);
    public static readonly Font SmallFont = new Font("Segoe UI", 8F);
    public static readonly Font HeadingFont = new Font("Segoe UI", 17F, FontStyle.Bold);
    public static readonly Font NumberFont = new Font("Segoe UI", 22F, FontStyle.Bold);
    public static readonly Font TouchFont = new Font("Segoe UI", 11F, FontStyle.Bold);
    public static readonly Font TotalFont = new Font("Segoe UI", 27F, FontStyle.Bold);
    public static readonly Font MonoFont = new Font("Consolas", 10F);

    private static readonly Dictionary<string, (Color Colour, string Glyph)> Icons = new()
    {
        ["dashboard"]   = (Color.FromArgb(17, 62, 112),   "D"),
        ["product"]     = (Color.FromArgb(0, 121, 168),   "P"),
        ["drink"]       = (Color.FromArgb(2, 132, 199),   "B"),
        ["snack"]       = (Color.FromArgb(194, 120, 3),   "S"),
        ["grocery"]     = (Color.FromArgb(46, 125, 50),   "G"),
        ["care"]        = (Color.FromArgb(156, 39, 176),  "C"),
        ["home"]        = (Color.FromArgb(120, 87, 44),   "H"),
        ["stationery"]  = (Color.FromArgb(21, 101, 192),  "N"),
        ["tech"]        = (Color.FromArgb(66, 66, 66),    "T"),
        ["fresh"]       = (Color.FromArgb(56, 142, 60),   "F"),
        ["sale"]        = (Color.FromArgb(0, 145, 145),   "$"),
        ["customer"]    = (Color.FromArgb(67, 88, 153),   "U"),
        ["report"]      = (Color.FromArgb(81, 45, 168),   "R"),
        ["restock"]     = (Color.FromArgb(2, 136, 209),   "+"),
        ["receipt"]     = (Color.FromArgb(0, 137, 123),   "R"),
        ["add"]         = (Color.FromArgb(22, 128, 72),   "+"),
        ["edit"]        = (Color.FromArgb(2, 136, 209),   "E"),
        ["delete"]      = (Color.FromArgb(190, 45, 45),   "X"),
        ["help"]        = (Color.FromArgb(81, 45, 168),   "?"),
        ["exit"]        = (Color.FromArgb(120, 120, 120), "O"),
        ["clock"]       = (Color.FromArgb(17, 62, 112),   "C"),
        ["search"]      = (Color.FromArgb(100, 116, 139), "?")
    };

    public static Image Icon(string key, int size = 32)
    {
        if (!Icons.TryGetValue(key, out var entry)) entry = (Primary, "?");

        Bitmap bitmap = new Bitmap(size, size);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using GraphicsPath path = RoundedRectangle(
                new Rectangle(1, 1, size - 2, size - 2), Math.Max(2, size / 5));
            using SolidBrush brush = new SolidBrush(entry.Colour);
            graphics.FillPath(brush, path);

            using Font font = new Font("Segoe UI Semibold", size * 0.52F, FontStyle.Bold);
            using StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            graphics.DrawString(entry.Glyph, font, Brushes.White,
                new RectangleF(0, 0, size, size), format);
        }
        return bitmap;
    }

    public static ImageList CreateImageList(bool large = false)
    {
        int size = large ? 32 : 16;
        ImageList images = new ImageList
        {
            ImageSize = new Size(size, size),
            ColorDepth = ColorDepth.Depth32Bit
        };
        foreach (string key in Icons.Keys) images.Images.Add(key, Icon(key, size));
        return images;
    }

    public static Label Heading(string text)
    {
        return new Label
        {
            Text = text,
            Font = HeadingFont,
            ForeColor = Primary,
            AutoSize = true
        };
    }

    public static Label Caption(string text)
    {
        return new Label
        {
            Text = text,
            Font = SmallFont,
            ForeColor = Muted,
            AutoSize = true
        };
    }

    public static Button ActionButton(string text, string iconKey, bool prominent = false)
    {
        return new Button
        {
            Text = text,
            Image = Icon(iconKey, 16),
            TextImageRelation = TextImageRelation.ImageBeforeText,
            ImageAlign = ContentAlignment.MiddleLeft,
            FlatStyle = FlatStyle.Flat,
            BackColor = prominent ? Primary : Color.White,
            ForeColor = prominent ? Color.White : Text,
            Font = UiFont,
            Padding = new Padding(8, 4, 8, 4),
            AutoSize = true,
            MinimumSize = new Size(104, 34),
            Cursor = Cursors.Hand,
            FlatAppearance = { BorderColor = prominent ? Primary : Border, BorderSize = 1 }
        };
    }

    public static Button ChipButton(string text, bool selected)
    {
        return new Button
        {
            Text = text,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            BackColor = selected ? Primary : Color.White,
            ForeColor = selected ? Color.White : Text,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderColor = selected ? Primary : Border, BorderSize = 1 },
            Padding = new Padding(10, 5, 10, 5),
            MinimumSize = new Size(84, 30),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
    }

    public static Button TileButton(string title, string price)
    {
        return new Button
        {
            Text = title + "\n" + price,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.White,
            ForeColor = Text,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderColor = Border, BorderSize = 1 },
            Size = new Size(148, 64),
            Margin = new Padding(0, 0, 8, 0),
            Cursor = Cursors.Hand
        };
    }

    public static Button PayButton(string text)
    {
        return new Button
        {
            Text = text,
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            BackColor = Success,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            Image = Icon("sale", 20),
            TextImageRelation = TextImageRelation.ImageBeforeText,
            Padding = new Padding(14, 8, 14, 8),
            MinimumSize = new Size(240, 56),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
    }

    public static Panel CardPanel()
    {
        return new Panel
        {
            BackColor = Card,
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 14, 14)
        };
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Border;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.Font = UiFont;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Primary;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        grid.ColumnHeadersHeight = 34;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 249, 252);
        grid.DefaultCellStyle.Padding = new Padding(4, 3, 4, 3);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 236, 247);
        grid.DefaultCellStyle.SelectionForeColor = Text;
    }

    public static TreeView CreateTree()
    {
        return new TreeView
        {
            ImageList = CreateImageList(false),
            Font = UiFont,
            HideSelection = false,
            BackColor = Color.White,
            BorderStyle = BorderStyle.None,
            LineColor = Border,
            ShowLines = true
        };
    }

    public static ListView CreateListView(bool largeIcons = false)
    {
        return new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            GridLines = false,
            SmallImageList = CreateImageList(false),
            LargeImageList = CreateImageList(true),
            BorderStyle = BorderStyle.None,
            Font = UiFont
        };
    }

    public static string Money(decimal value) => "KSh " + value.ToString("N2");

    private static GraphicsPath RoundedRectangle(Rectangle rectangle, int radius)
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
