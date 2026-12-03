using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace NexaMartPOS;

public static class Theme
{
    public static readonly Color Maroon = Color.FromArgb(0x7A, 0x1E, 0x2B);
    public static readonly Color MaroonDark = Color.FromArgb(0x5B, 0x16, 0x20);
    public static readonly Color MaroonSoft = Color.FromArgb(0xF7, 0xEA, 0xEC);
    public static readonly Color DashboardBackground = Color.FromArgb(0xF8, 0xF7, 0xF5);
    public static readonly Color Slate = Color.FromArgb(0x11, 0x18, 0x27);
    public static readonly Color SlateElevated = Color.FromArgb(0x1F, 0x2A, 0x3D);
    public static readonly Color NavInactive = Color.FromArgb(0xCB, 0xD5, 0xE1);
    public static readonly Color GreyBar = Color.FromArgb(0xCB, 0xD5, 0xE1);
    public static readonly Color Shadow = Color.FromArgb(18, 15, 23, 42);

    public static readonly Color Primary = Maroon;
    public static readonly Color PrimaryDark = MaroonDark;
    public static readonly Color Accent = Maroon;
    public static readonly Color AccentDark = MaroonDark;
    public static readonly Color AccentSoft = MaroonSoft;
    public static readonly Color Background = DashboardBackground;
    public static readonly Color Card = Color.White;
    public static readonly Color Paper = Color.White;
    public static readonly Color PaperAlt = Color.FromArgb(0xF8, 0xFA, 0xFC);
    public static readonly Color Text = Color.FromArgb(0x11, 0x18, 0x27);
    public static readonly Color Ink = Color.FromArgb(0x11, 0x18, 0x27);
    public static readonly Color Muted = Color.FromArgb(0x64, 0x74, 0x8B);
    public static readonly Color Border = Color.FromArgb(0xE2, 0xE8, 0xF0);
    public static readonly Color Line = Color.FromArgb(0xE2, 0xE8, 0xF0);
    public static readonly Color Success = Color.FromArgb(0x16, 0x7A, 0x54);
    public static readonly Color Danger = Color.FromArgb(0xDC, 0x26, 0x26);
    public static readonly Color Warning = Color.FromArgb(0xB4, 0x53, 0x09);
    public static readonly Color SurfaceTint = Color.FromArgb(0xF8, 0xFA, 0xFC);
    public static readonly Color PrimarySoft = Color.FromArgb(0xF1, 0xF5, 0xF9);
    public static readonly Color SuccessSoft = Color.FromArgb(0xEC, 0xFD, 0xF5);
    public static readonly Color Nav = Slate;
    public static readonly Color NavElevated = SlateElevated;
    public static readonly Color NavText = Color.White;
    public static readonly Color NavMuted = NavInactive;

    private static readonly string SansName = FindSansName();

    public static readonly Font BodyFont = Sans(9.5F);
    public static readonly Font UiFont = Sans(9F);
    public static readonly Font SmallFont = Sans(8F);
    public static readonly Font TinyFont = Sans(7.5F);
    public static readonly Font SectionFont = Sans(8F, FontStyle.Bold);
    public static readonly Font DisplayFont = Sans(18F, FontStyle.Bold);
    public static readonly Font HeadingFont = Sans(14F, FontStyle.Bold);
    public static readonly Font NumberFont = Sans(18F, FontStyle.Bold);
    public static readonly Font TouchFont = Sans(10.5F, FontStyle.Bold);
    public static readonly Font TotalFont = Sans(18F, FontStyle.Bold);
    public static readonly Font MonoFont = Sans(9.5F);
    public static readonly Font NavFont = Sans(9.5F);
    public static readonly Font NavFontBold = Sans(9.5F, FontStyle.Bold);

    public static readonly System.Drawing.Icon AppIcon = LoadAppIcon();

    private static System.Drawing.Icon LoadAppIcon()
    {
        try
        {
            string exe = Application.ExecutablePath;
            if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
            {
                System.Drawing.Icon extracted = System.Drawing.Icon.ExtractAssociatedIcon(exe);
                if (extracted != null) return extracted;
            }
        }
        catch { }

        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(path)) return new System.Drawing.Icon(path);
        }
        catch { }

        return SystemIcons.Application;
    }

    private static readonly Dictionary<string, (Color Colour, string Glyph)> Icons = new()
    {
        ["dashboard"]   = (Color.FromArgb(61, 74, 50),    "D"),
        ["product"]     = (Color.FromArgb(176, 92, 59),   "P"),
        ["drink"]       = (Color.FromArgb(84, 110, 122),  "B"),
        ["snack"]       = (Color.FromArgb(178, 123, 44),  "S"),
        ["grocery"]     = (Color.FromArgb(95, 122, 74),   "G"),
        ["care"]        = (Color.FromArgb(126, 86, 104),  "C"),
        ["home"]        = (Color.FromArgb(120, 92, 62),   "H"),
        ["stationery"]  = (Color.FromArgb(64, 86, 104),   "N"),
        ["tech"]        = (Color.FromArgb(72, 70, 66),    "T"),
        ["fresh"]       = (Color.FromArgb(88, 126, 80),   "F"),
        ["sale"]        = (Color.FromArgb(176, 92, 59),   "$"),
        ["customer"]    = (Color.FromArgb(92, 86, 120),   "U"),
        ["report"]      = (Color.FromArgb(108, 79, 102),  "R"),
        ["restock"]     = (Color.FromArgb(84, 110, 122),  "+"),
        ["receipt"]     = (Color.FromArgb(78, 112, 102),  "R"),
        ["add"]         = (Color.FromArgb(95, 122, 74),   "+"),
        ["edit"]        = (Color.FromArgb(84, 110, 122),  "E"),
        ["delete"]      = (Color.FromArgb(163, 61, 46),   "X"),
        ["help"]        = (Color.FromArgb(108, 79, 102),  "?"),
        ["exit"]        = (Color.FromArgb(120, 112, 100), "O"),
        ["clock"]       = (Color.FromArgb(61, 74, 50),    "C"),
        ["search"]      = (Color.FromArgb(123, 112, 96),  "?")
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
                new Rectangle(1, 1, size - 2, size - 2), Math.Max(3, size / 4));
            using SolidBrush brush = new SolidBrush(entry.Colour);
            graphics.FillPath(brush, path);

            using Font font = Sans(size * 0.48F, FontStyle.Bold);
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

    public static Image NavIcon(string key, int size = 18, Color? colour = null)
    {
        Color tint = colour ?? NavText;
        Bitmap bitmap = new Bitmap(size, size);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using Pen pen = new Pen(tint, 1.7F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using SolidBrush brush = new SolidBrush(tint);
        float s = size;
        float p = 2.5F;

        switch (key)
        {
            case "dashboard":
                graphics.DrawRectangle(pen, p, p, s * 0.34F, s * 0.34F);
                graphics.DrawRectangle(pen, s * 0.56F, p, s * 0.34F, s * 0.34F);
                graphics.DrawRectangle(pen, p, s * 0.56F, s * 0.34F, s * 0.34F);
                graphics.DrawRectangle(pen, s * 0.56F, s * 0.56F, s * 0.34F, s * 0.34F);
                break;
            case "sale":
                graphics.DrawRectangle(pen, s * 0.15F, s * 0.32F, s * 0.70F, s * 0.56F);
                graphics.DrawArc(pen, s * 0.32F, s * 0.08F, s * 0.36F, s * 0.40F, 180, 180);
                break;
            case "product":
                graphics.DrawRectangle(pen, s * 0.14F, s * 0.24F, s * 0.72F, s * 0.60F);
                graphics.DrawLine(pen, s * 0.14F, s * 0.40F, s * 0.86F, s * 0.40F);
                graphics.DrawLine(pen, s * 0.38F, s * 0.24F, s * 0.38F, s * 0.40F);
                graphics.DrawLine(pen, s * 0.62F, s * 0.24F, s * 0.62F, s * 0.40F);
                break;
            case "customer":
                graphics.DrawEllipse(pen, s * 0.32F, s * 0.10F, s * 0.36F, s * 0.36F);
                graphics.DrawArc(pen, s * 0.14F, s * 0.50F, s * 0.72F, s * 0.54F, 180, 180);
                break;
            case "receipt":
                graphics.DrawRectangle(pen, s * 0.20F, s * 0.10F, s * 0.60F, s * 0.80F);
                graphics.DrawLine(pen, s * 0.32F, s * 0.34F, s * 0.68F, s * 0.34F);
                graphics.DrawLine(pen, s * 0.32F, s * 0.50F, s * 0.68F, s * 0.50F);
                graphics.DrawLine(pen, s * 0.32F, s * 0.66F, s * 0.56F, s * 0.66F);
                break;
            case "report":
                graphics.DrawLine(pen, s * 0.16F, s * 0.84F, s * 0.84F, s * 0.84F);
                graphics.DrawLine(pen, s * 0.28F, s * 0.70F, s * 0.28F, s * 0.42F);
                graphics.DrawLine(pen, s * 0.50F, s * 0.70F, s * 0.50F, s * 0.22F);
                graphics.DrawLine(pen, s * 0.72F, s * 0.70F, s * 0.72F, s * 0.32F);
                break;
            case "restock":
                graphics.DrawRectangle(pen, s * 0.14F, s * 0.24F, s * 0.58F, s * 0.60F);
                graphics.DrawLine(pen, s * 0.72F, s * 0.62F, s * 0.72F, s * 0.92F);
                graphics.DrawLine(pen, s * 0.58F, s * 0.77F, s * 0.86F, s * 0.77F);
                break;
            case "help":
                graphics.DrawEllipse(pen, s * 0.14F, s * 0.10F, s * 0.72F, s * 0.72F);
                using (Font font = Sans(s * 0.44F, FontStyle.Bold))
                using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    graphics.DrawString("?", font, brush, new RectangleF(0, 0, s, s * 0.92F), format);
                break;
            case "settings":
                graphics.DrawEllipse(pen, s * 0.34F, s * 0.34F, s * 0.32F, s * 0.32F);
                graphics.DrawLine(pen, s * 0.50F, s * 0.14F, s * 0.50F, s * 0.28F);
                graphics.DrawLine(pen, s * 0.50F, s * 0.72F, s * 0.50F, s * 0.86F);
                graphics.DrawLine(pen, s * 0.14F, s * 0.50F, s * 0.28F, s * 0.50F);
                graphics.DrawLine(pen, s * 0.72F, s * 0.50F, s * 0.86F, s * 0.50F);
                break;
            default:
                using (Font font = Sans(s * 0.52F, FontStyle.Bold))
                using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    graphics.DrawString(key.Substring(0, 1).ToUpperInvariant(), font, brush, new RectangleF(0, 0, s, s), format);
                break;
        }
        return bitmap;
    }

    public static ImageList CreateImageList(bool large = false)
    {
        int size = large ? 32 : 18;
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
            ForeColor = Ink,
            AutoSize = true
        };
    }

    public static Label PageTitle(string text)
    {
        return new Label
        {
            Text = text,
            Font = DisplayFont,
            ForeColor = Ink,
            AutoSize = true
        };
    }

    public static Label Caption(string text)
    {
        return new Label
        {
            Text = text,
            Font = BodyFont,
            ForeColor = Muted,
            AutoSize = true
        };
    }

    public static Label SectionLabel(string text)
    {
        return new Label
        {
            Text = text.ToUpperInvariant(),
            Font = SectionFont,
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
            BackColor = prominent ? Accent : Paper,
            ForeColor = prominent ? Color.White : Ink,
            Font = BodyFont,
            Padding = new Padding(10, 5, 10, 5),
            AutoSize = true,
            MinimumSize = new Size(104, 36),
            Cursor = Cursors.Hand,
            FlatAppearance =
            {
                BorderColor = prominent ? Accent : Border,
                BorderSize = 1,
                MouseOverBackColor = prominent ? AccentDark : SurfaceTint,
                MouseDownBackColor = prominent ? AccentDark : PrimarySoft
            }
        };
    }

    public static Button QuietButton(string text, string iconKey)
    {
        Button button = ActionButton(text, iconKey);
        button.BackColor = Color.Transparent;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = SurfaceTint;
        button.MinimumSize = new Size(84, 32);
        return button;
    }

    public static Button ChipButton(string text, bool selected)
    {
        return new Button
        {
            Text = text,
            Font = SmallFont,
            BackColor = selected ? Accent : Paper,
            ForeColor = selected ? Color.White : Ink,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance =
            {
                BorderColor = selected ? Accent : Border,
                BorderSize = 1,
                MouseOverBackColor = selected ? AccentDark : AccentSoft
            },
            Padding = new Padding(10, 2, 10, 2),
            MinimumSize = new Size(72, 25),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
    }

    public static Button TileButton(string title, string price)
    {
        return new Button
        {
            Text = title + "\n" + price,
            Font = Sans(8.5F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Paper,
            ForeColor = Ink,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance =
            {
                BorderColor = Border,
                BorderSize = 1,
                MouseOverBackColor = AccentSoft
            },
            Size = new Size(146, 62),
            Margin = new Padding(0, 0, 8, 0),
            Cursor = Cursors.Hand
        };
    }

    public static Button PayButton(string text)
    {
        return new Button
        {
            Text = text,
            Font = Sans(12.5F, FontStyle.Bold),
            BackColor = Success,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance =
            {
                BorderSize = 0,
                MouseOverBackColor = Color.FromArgb(82, 106, 63),
                MouseDownBackColor = Color.FromArgb(70, 92, 54)
            },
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
        Panel panel = new Panel
        {
            BackColor = Paper,
            Padding = new Padding(18),
            Margin = new Padding(0)
        };
        panel.Paint += (sender, e) =>
        {
            using (SolidBrush shadow = new SolidBrush(Shadow))
                e.Graphics.FillRectangle(shadow, 1, 2, panel.Width - 1, panel.Height - 1);
            using Pen pen = new Pen(Border);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    public static TextBox SearchBox(string placeholder = "")
    {
        return new TextBox
        {
            Font = Sans(10F),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Paper,
            ForeColor = Ink,
            PlaceholderText = placeholder
        };
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Paper;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Border;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.Font = BodyFont;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Primary;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Paper;
        grid.ColumnHeadersDefaultCellStyle.Font = SectionFont;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(7, 6, 7, 6);
        grid.ColumnHeadersHeight = 38;
        grid.RowTemplate.Height = 32;
        grid.AlternatingRowsDefaultCellStyle.BackColor = PaperAlt;
        grid.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        grid.DefaultCellStyle.SelectionBackColor = AccentSoft;
        grid.DefaultCellStyle.SelectionForeColor = Ink;
    }

    public static TreeView CreateTree()
    {
        return new TreeView
        {
            ImageList = CreateImageList(false),
            Font = BodyFont,
            HideSelection = false,
            BackColor = Paper,
            BorderStyle = BorderStyle.None,
            LineColor = Border,
            ShowLines = false,
            ItemHeight = 28,
            Indent = 18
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
            Font = BodyFont,
            BackColor = Paper,
            ForeColor = Ink
        };
    }

    public static string Money(decimal value) => LocaleService.Money(value);

    public static string Money0(decimal value) => LocaleService.Money0(value);

    public static bool DarkMode { get; private set; }

    public static void ApplyDarkMode(bool enable)
    {
        DarkMode = enable;
    }

    private static string FindSansName()
    {
        foreach (FontFamily family in FontFamily.Families)
        {
            if (string.Equals(family.Name, "Inter", StringComparison.OrdinalIgnoreCase))
                return family.Name;
        }
        return "Segoe UI";
    }

    public static Font Sans(float size, FontStyle style = FontStyle.Regular)
    {
        return new Font(SansName, size, style);
    }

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
