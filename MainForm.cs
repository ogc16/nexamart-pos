using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace NexaMartPOS;

public sealed class MainForm : Form
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr handle);

    private readonly MenuStrip _menu = new MenuStrip();
    private readonly ToolStrip _toolbar = new ToolStrip();
    private readonly StatusStrip _statusBar = new StatusStrip();
    private readonly ToolStripStatusLabel _statusText = new ToolStripStatusLabel();
    private readonly ToolStripStatusLabel _clock = new ToolStripStatusLabel();
    private readonly Timer _clockTimer = new Timer();
    private readonly string _captureDirectory;
    private readonly string[] _captureSteps =
    {
        "dashboard", "products", "pos", "customers",
        "transactions", "reports", "restock", "itemqr", "receiptqr"
    };

    private Timer _captureTimer;
    private int _captureStep;

    public MainForm(string captureDirectory = null)
    {
        _captureDirectory = captureDirectory;

        Text = "NexaMart POS  |  Retail Transaction System";
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1024, 680);
        Font = Theme.UiFont;
        BackColor = Theme.Background;
        ShowIcon = false;

        BuildMenu();
        BuildToolbar();
        BuildStatusBar();

        if (_captureDirectory != null)
        {
            Directory.CreateDirectory(_captureDirectory);
            SetCaptureMode();
        }
    }

    public Form OpenChild<T>() where T : Form, new()
    {
        return OpenChild(new T());
    }

    public Form OpenChild(Form child)
    {
        Form existing = MdiChildren.FirstOrDefault(form => form.GetType() == child.GetType());
        if (existing != null)
        {
            if (existing.WindowState == FormWindowState.Minimized)
                existing.WindowState = FormWindowState.Maximized;
            existing.Activate();
            child.Dispose();
            _statusText.Text = "Active: " + existing.Text;
            return existing;
        }

        child.MdiParent = this;
        child.WindowState = FormWindowState.Maximized;
        child.Show();
        child.Activate();
        _statusText.Text = "Opened: " + child.Text;
        return child;
    }

    private void BuildMenu()
    {
        _menu.BackColor = Color.White;
        _menu.Padding = new Padding(10, 3, 0, 3);
        _menu.Font = Theme.UiFont;

        ToolStripMenuItem file = new ToolStripMenuItem("&File");
        file.DropDownItems.Add(MenuItem("Dashboard", "dashboard", (s, e) => OpenChild<DashboardForm>()));
        file.DropDownItems.Add(MenuItem("New Sale", "sale", (s, e) => OpenChild<POSForm>(), Keys.Control | Keys.N));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(MenuItem("Exit", "exit", (s, e) => Close(), Keys.Alt | Keys.F4));

        ToolStripMenuItem inventory = new ToolStripMenuItem("&Inventory");
        inventory.DropDownItems.Add(MenuItem("Products & Stock", "product", (s, e) => OpenChild<ProductsForm>(), Keys.Control | Keys.P));
        inventory.DropDownItems.Add(MenuItem("Receive Stock", "restock", (s, e) => OpenChild<RestockForm>(), Keys.Control | Keys.R));

        ToolStripMenuItem sales = new ToolStripMenuItem("&Sales");
        sales.DropDownItems.Add(MenuItem("Point of Sale", "sale", (s, e) => OpenChild<POSForm>(), Keys.Control | Keys.N));
        sales.DropDownItems.Add(MenuItem("Sales History", "receipt", (s, e) => OpenChild<TransactionsForm>(), Keys.Control | Keys.H));
        sales.DropDownItems.Add(MenuItem("Customers", "customer", (s, e) => OpenChild<CustomersForm>(), Keys.Control | Keys.U));

        ToolStripMenuItem reports = new ToolStripMenuItem("&Reports");
        reports.DropDownItems.Add(MenuItem("Report Center", "report", (s, e) => OpenChild<ReportsForm>(), Keys.Control | Keys.G));

        ToolStripMenuItem help = new ToolStripMenuItem("&Help");
        help.DropDownItems.Add(MenuItem("User Guide", "help", (s, e) => new HelpForm().ShowDialog(this)));

        _menu.Items.AddRange(new ToolStripItem[] { file, inventory, sales, reports, help });
        Controls.Add(_menu);
    }

    private static ToolStripMenuItem MenuItem(string text, string iconKey, EventHandler handler, Keys shortcut = Keys.None)
    {
        ToolStripMenuItem item = new ToolStripMenuItem(text, Theme.Icon(iconKey, 16))
        {
            ShowShortcutKeys = shortcut != Keys.None,
            ShortcutKeys = shortcut
        };
        item.Click += handler;
        return item;
    }

    private void BuildToolbar()
    {
        _toolbar.BackColor = Color.White;
        _toolbar.GripStyle = ToolStripGripStyle.Hidden;
        _toolbar.ImageScalingSize = new Size(32, 32);
        _toolbar.Padding = new Padding(14, 5, 0, 5);
        _toolbar.AutoSize = false;
        _toolbar.Height = 62;

        _toolbar.Items.Add(ToolButton("Dashboard", "dashboard", (s, e) => OpenChild<DashboardForm>()));
        _toolbar.Items.Add(ToolButton("New Sale", "sale", (s, e) => OpenChild<POSForm>()));
        _toolbar.Items.Add(ToolButton("Products", "product", (s, e) => OpenChild<ProductsForm>()));
        _toolbar.Items.Add(ToolButton("Customers", "customer", (s, e) => OpenChild<CustomersForm>()));
        _toolbar.Items.Add(ToolButton("Sales History", "receipt", (s, e) => OpenChild<TransactionsForm>()));
        _toolbar.Items.Add(ToolButton("Reports", "report", (s, e) => OpenChild<ReportsForm>()));
        _toolbar.Items.Add(ToolButton("Receive Stock", "restock", (s, e) => OpenChild<RestockForm>()));
        _toolbar.Items.Add(new ToolStripSeparator { Margin = new Padding(8, 0, 8, 0) });
        _toolbar.Items.Add(ToolButton("Exit", "exit", (s, e) => Close()));

        Controls.Add(_toolbar);
    }

    private static ToolStripButton ToolButton(string text, string iconKey, EventHandler handler)
    {
        ToolStripButton button = new ToolStripButton(text, Theme.Icon(iconKey, 32))
        {
            DisplayStyle = ToolStripItemDisplayStyle.ImageAndText,
            TextImageRelation = TextImageRelation.ImageAboveText,
            ImageScaling = ToolStripItemImageScaling.None,
            Font = Theme.SmallFont,
            ForeColor = Theme.Text,
            Padding = new Padding(7, 2, 7, 2),
            AutoSize = true
        };
        button.Click += handler;
        return button;
    }

    private void BuildStatusBar()
    {
        _statusBar.SizingGrip = false;
        _statusBar.BackColor = Color.White;
        _statusBar.Padding = new Padding(8, 0, 8, 0);

        _statusText.Text = "Ready";
        _statusText.Spring = true;
        _statusText.ForeColor = Theme.Text;

        ToolStripStatusLabel databaseLabel = new ToolStripStatusLabel
        {
            Text = "Database: SQLite (nexamart.db)",
            ForeColor = Theme.Muted
        };
        _clock.ForeColor = Theme.Primary;
        _clock.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

        _statusBar.Items.AddRange(new ToolStripItem[] { _statusText, databaseLabel, _clock });
        Controls.Add(_statusBar);

        _clockTimer.Interval = 1000;
        _clockTimer.Tick += (s, e) => _clock.Text = DateTime.Now.ToString("ddd, dd MMM yyyy   HH:mm:ss");
        _clockTimer.Start();
    }

    private void SetCaptureMode()
    {
        TopMost = true;
        _captureTimer = new Timer { Interval = 1000 };
        _captureTimer.Tick += CaptureTick;
        _captureTimer.Start();
    }

    private void CaptureTick(object sender, EventArgs e)
    {
        _captureTimer.Stop();

        if (_captureStep > 0)
        {
            Activate();
            SetForegroundWindow(Handle);
            Application.DoEvents();
            CaptureWindow(_captureSteps[_captureStep - 1]);
        }

        if (_captureStep >= _captureSteps.Length)
        {
            _captureTimer.Dispose();
            _clockTimer.Dispose();
            Application.Exit();
            return;
        }

        string step = _captureSteps[_captureStep];
        switch (step)
        {
            case "dashboard":
                OpenChild<DashboardForm>();
                break;
            case "products":
                OpenChild<ProductsForm>();
                break;
            case "pos":
                ((POSForm)OpenChild<POSForm>()).DemoSeedCart();
                break;
            case "customers":
                OpenChild<CustomersForm>();
                break;
            case "transactions":
                ((TransactionsForm)OpenChild<TransactionsForm>()).ApplyFilter();
                break;
            case "reports":
                ((ReportsForm)OpenChild<ReportsForm>()).SelectDefaultReport();
                break;
            case "restock":
                OpenChild<RestockForm>();
                break;
            case "itemqr":
                Product qrProduct = Database.GetProducts().FirstOrDefault();
                if (qrProduct != null)
                {
                    ItemQrForm label = new ItemQrForm(qrProduct) { TopMost = true };
                    label.Show();
                }
                break;
            case "receiptqr":
                string qrInvoice = Convert.ToString(Database.Scalar("SELECT InvoiceNo FROM Sales ORDER BY Id DESC LIMIT 1"));
                if (!string.IsNullOrEmpty(qrInvoice))
                {
                    ReceiptForm receipt = new ReceiptForm(qrInvoice) { TopMost = true };
                    receipt.Show();
                }
                break;
        }

        _captureStep++;
        _captureTimer.Start();
    }

    private void CaptureWindow(string name)
    {
        Rectangle bounds = Bounds;
        using Bitmap bitmap = new Bitmap(bounds.Width, bounds.Height);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size);
        }

        string path = Path.Combine(_captureDirectory, $"{_captureStep:00}_{name}.png");
        bitmap.Save(path, ImageFormat.Png);
    }
}
