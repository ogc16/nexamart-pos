using System;
using System.Collections.Generic;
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
    private const int SidebarExpandedWidth = 224;
    private const int SidebarCollapsedWidth = 60;

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr handle);

    public static MainForm Current { get; private set; }

    private Panel _sidebar;
    private readonly Label _pageTitle = new Label();
    private readonly Label _pageSubtitle = new Label();
    private readonly MenuStrip _menu = new MenuStrip();
    private readonly ToolStrip _toolbar = new ToolStrip();
    private readonly StatusStrip _statusStrip = new StatusStrip();
    private readonly ToolStripStatusLabel _statusText = new ToolStripStatusLabel();
    private readonly ToolStripStatusLabel _statusDate = new ToolStripStatusLabel();
    private readonly ToolStripStatusLabel _clock = new ToolStripStatusLabel();
    private readonly Label _topDate = new Label();
    private readonly Dictionary<Type, Form> _openForms = new Dictionary<Type, Form>();
    private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
    private readonly Dictionary<string, string> _navIconKeys = new Dictionary<string, string>();
    private readonly Dictionary<Type, string> _navKeys = new Dictionary<Type, string>
    {
        [typeof(DashboardForm)] = "dashboard",
        [typeof(POSForm)] = "pos",
        [typeof(ProductsForm)] = "products",
        [typeof(CustomersForm)] = "customers",
        [typeof(TransactionsForm)] = "sales",
        [typeof(ReportsForm)] = "reports",
        [typeof(RestockForm)] = "restock",
        [typeof(ShiftForm)] = "shifts",
        [typeof(PromotionsForm)] = "promotions",
        [typeof(StockCountForm)] = "stockcount",
        [typeof(SettingsForm)] = "settings"
    };
    private string SubtitleFor(Type type)
    {
        if (type == typeof(DashboardForm)) return LocaleService.T("subtitle.dashboard", "Today at a glance");
        if (type == typeof(POSForm)) return LocaleService.T("subtitle.pos", "Scan, choose, and complete a sale without leaving the counter");
        if (type == typeof(ProductsForm)) return LocaleService.T("subtitle.products", "Catalogue, categories, pricing, and stock levels");
        if (type == typeof(CustomersForm)) return LocaleService.T("subtitle.customers", "Customer records and their purchase history");
        if (type == typeof(TransactionsForm)) return LocaleService.T("subtitle.sales", "Search past sales, inspect lines, and reopen receipts");
        if (type == typeof(ReportsForm)) return LocaleService.T("subtitle.reports", "Operational reports built from the live database");
        if (type == typeof(RestockForm)) return LocaleService.T("subtitle.restock", "Receive a supplier delivery and keep the stock trail clean");
        if (type == typeof(ShiftForm)) return LocaleService.T("subtitle.shifts", "Open/close shifts, cash drawer, and X/Z reports");
        if (type == typeof(PromotionsForm)) return LocaleService.T("subtitle.promotions", "Manage product promotions and specials");
        if (type == typeof(StockCountForm)) return LocaleService.T("subtitle.stockcount", "Count physical stock and post variances");
        if (type == typeof(SettingsForm)) return LocaleService.T("subtitle.settings", "Language, currency, and terminal formatting");
        return LocaleService.T("subtitle.default", "NexaMart retail workspace");
    }

    private readonly Timer _clockTimer = new Timer();
    private readonly string _captureDirectory;
    private readonly string[] _captureSteps =
    {
        "dashboard", "products", "pos", "customers",
        "transactions", "reports", "restock", "itemqr", "receiptqr"
    };

    private Timer _captureTimer;
    private int _captureStep;

    private bool _collapsed = false;
    private Form _currentForm;
    public bool SignOutRequested { get; private set; }
    public MainForm(string captureDirectory = null)
    {
        Current = this;
        _captureDirectory = captureDirectory;

        // True WinForms MDI parent. The framework MdiClient stays a direct
        // child of this form; the sidebar, app bar and status bar are docked
        // around it so it occupies only the central workspace area.
        IsMdiContainer = true;
        Load += (s, e) =>
        {
            if (_currentForm == null) OpenChild<POSForm>();
        };

        Text = "NexaMart POS";
        Icon = Theme.AppIcon;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1024, 680);
        Font = Theme.BodyFont;
        BackColor = Theme.Background;
        ShowIcon = true;
        DoubleBuffered = true;

        BuildShell();
        LocaleService.SettingsChanged += OnLocaleSettingsChanged;
        FormClosed += (s, e) => LocaleService.SettingsChanged -= OnLocaleSettingsChanged;

        if (_captureDirectory != null)
        {
            Directory.CreateDirectory(_captureDirectory);
            SetCaptureMode();
        }
    }

    private void OnLocaleSettingsChanged()
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(new Action(OnLocaleSettingsChanged)); return; }

        RefreshNavLabels();

        Type currentType = _currentForm?.GetType();
        List<Form> forms = _openForms.Values.ToList();
        foreach (Form form in forms)
        {
            // MDI children are removed from the MdiClient when disposed.
            form.Dispose();
        }
        _openForms.Clear();
        _currentForm = null;

        if (currentType != null)
        {
            if (currentType == typeof(SettingsForm)) OpenChild<SettingsForm>();
            else if (currentType == typeof(DashboardForm)) OpenChild<DashboardForm>();
            else if (currentType == typeof(POSForm)) OpenChild<POSForm>();
            else if (currentType == typeof(ProductsForm)) OpenChild<ProductsForm>();
            else if (currentType == typeof(CustomersForm)) OpenChild<CustomersForm>();
            else if (currentType == typeof(TransactionsForm)) OpenChild<TransactionsForm>();
            else if (currentType == typeof(ReportsForm)) OpenChild<ReportsForm>();
            else if (currentType == typeof(RestockForm)) OpenChild<RestockForm>();
            else if (currentType == typeof(ShiftForm)) OpenChild<ShiftForm>();
            else if (currentType == typeof(PromotionsForm)) OpenChild<PromotionsForm>();
            else if (currentType == typeof(StockCountForm)) OpenChild<StockCountForm>();
            else OpenChild<POSForm>();
        }

        _statusText.Text = LocaleService.T("status.locale_applied", "Locale settings applied.");
    }

    private void RefreshNavLabels()
    {
        void Set(string key, string textKey, string fallback)
        {
            if (_navButtons.TryGetValue(key, out Button b)) b.Text = "  " + LocaleService.T(textKey, fallback);
        }

        Set("dashboard", "nav.dashboard", "Dashboard");
        Set("pos", "nav.pos", "New Sale");
        Set("products", "nav.products", "Products");
        Set("customers", "nav.customers", "Customers");
        Set("sales", "nav.sales", "Sales History");
        Set("reports", "nav.reports", "Reports");
        Set("restock", "nav.restock", "Receive Stock");
        Set("shifts", "nav.shifts", "Shifts / Drawer");
        Set("promotions", "nav.promotions", "Promotions");
        Set("stockcount", "nav.stockcount", "Stock Count");
        Set("settings", "nav.settings", "Settings");
        Set("help", "nav.userguide", "User Guide");
        Set("exit", "nav.exit", "Exit");
    }

    public Form OpenChild<T>() where T : Form, new()
    {
        return OpenChild(new T());
    }

    public Form OpenChild(Form child)
    {
        Type type = child.GetType();

        if (child is ReportsForm && !AppSession.IsAdmin)
        {
            child.Dispose();
            _statusText.Text = LocaleService.T("main.reports_admin_only", "Reports require an Admin sign-in.");
            return null;
        }

        _openForms.TryGetValue(type, out Form existing);

        if (existing != null && child is RestockForm)
        {
            // Restock always opens a fresh form. Disposing an MDI child also
            // removes it from the MdiClient.
            existing.Dispose();
            _openForms.Remove(type);
            existing = null;
        }

        if (existing != null)
        {
            child.Dispose();
            ShowForm(existing);
            return existing;
        }

        child.MdiParent = this;
        child.FormBorderStyle = FormBorderStyle.None;
        child.WindowState = FormWindowState.Maximized;
        child.MaximizeBox = false;
        child.MinimizeBox = false;
        child.ShowInTaskbar = false;
        child.StartPosition = FormStartPosition.Manual;
        child.BackColor = Theme.Background;
        child.FormClosed += (s, e) =>
        {
            if (_openForms.TryGetValue(type, out Form closed) && ReferenceEquals(closed, child))
                _openForms.Remove(type);
        };
        _openForms[type] = child;
        ShowForm(child);
        return child;
    }

    private void ShowForm(Form form)
    {
        foreach (Form open in _openForms.Values)
        {
            if (open != form) open.Hide();
        }

        form.WindowState = FormWindowState.Maximized;
        form.Show();
        form.BringToFront();
        form.Activate();
        _currentForm = form;
        _pageTitle.Text = form.Text;
        _pageSubtitle.Text = SubtitleFor(form.GetType());
        _statusText.Text = LocaleService.T("main.opened", "Opened: ") + form.Text;

        if (_navKeys.TryGetValue(form.GetType(), out string key))
            SetActiveNav(key);
    }

    private void BuildShell()
    {
        // The MdiClient created by IsMdiContainer is already docked Fill as a
        // direct child of this form. Docking the chrome directly on the parent
        // leaves the client with only the central workspace area. Reparenting
        // the MdiClient would make IsMdiContainer false and break MdiParent.
        _sidebar = BuildSidebar();
        _sidebar.Dock = DockStyle.Left;
        _sidebar.Width = SidebarExpandedWidth;
        Controls.Add(_sidebar);

        Panel appBar = BuildAppBar();
        appBar.Dock = DockStyle.Top;
        appBar.Height = 104;
        Controls.Add(appBar);

        // Real WinForms menu, toolbar and status strip. They are docked on the
        // MDI parent itself, not a nested panel, so the MdiClient stays a direct
        // child and IsMdiContainer remains true. Later Top-docked controls sit
        // above earlier ones, so the menu is added after the toolbar.
        BuildMenu();
        BuildToolbar();
        Controls.Add(_toolbar);
        Controls.Add(_menu);
        MainMenuStrip = _menu;

        BuildStatusBar();
        Controls.Add(_statusStrip);

        _clockTimer.Interval = 1000;
        _clockTimer.Tick += (s, e) => UpdateClock();
        _clockTimer.Start();
        UpdateClock();
    }

    private static ToolStripMenuItem MenuAction(string text, EventHandler onClick)
    {
        ToolStripMenuItem item = new ToolStripMenuItem(text);
        item.Click += onClick;
        return item;
    }

    private void BuildMenu()
    {
        _menu.Font = Theme.BodyFont;
        _menu.BackColor = Theme.Paper;
        _menu.ForeColor = Theme.Ink;
        _menu.Items.AddRange(new ToolStripItem[]
        {
            new ToolStripMenuItem("&File", null,
                MenuAction("&New Sale\tCtrl+N", (s, e) => OpenChild<POSForm>()),
                MenuAction("&Products\tCtrl+P", (s, e) => OpenChild<ProductsForm>()),
                MenuAction("&Customers\tCtrl+U", (s, e) => OpenChild<CustomersForm>()),
                new ToolStripSeparator(),
                MenuAction("E&xit", (s, e) => Close())),

            new ToolStripMenuItem("&Stock", null,
                MenuAction("&Receive Stock\tCtrl+R", (s, e) => OpenChild<RestockForm>()),
                MenuAction("&Stock Count", (s, e) => OpenChild<StockCountForm>()),
                MenuAction("&Promotions", (s, e) => OpenChild<PromotionsForm>())),

            new ToolStripMenuItem("&Sales", null,
                MenuAction("&Dashboard", (s, e) => OpenChild<DashboardForm>()),
                MenuAction("Sales &History\tCtrl+H", (s, e) => OpenChild<TransactionsForm>())),

            new ToolStripMenuItem("&Reports\tCtrl+G", null,
                MenuAction("&Report Center", (s, e) => OpenChild<ReportsForm>())),

            new ToolStripMenuItem("&Shift", null,
                MenuAction("Shifts / &Drawer", (s, e) => OpenChild<ShiftForm>())),

            new ToolStripMenuItem("&Settings", null,
                MenuAction("&Settings", (s, e) => OpenChild<SettingsForm>())),

            new ToolStripMenuItem("&Help\tF1", null,
                MenuAction("&User Guide", (s, e) => new HelpForm().ShowDialog(this)))
        });
    }

    private void BuildToolbar()
    {
        _toolbar.Font = Theme.UiFont;
        _toolbar.BackColor = Theme.Paper;
        _toolbar.ForeColor = Theme.Ink;
        _toolbar.GripStyle = ToolStripGripStyle.Hidden;
        _toolbar.Padding = new Padding(12, 2, 0, 2);

        AddToolButton("New Sale", "sale", (s, e) => OpenChild<POSForm>());
        AddToolButton("Products", "product", (s, e) => OpenChild<ProductsForm>());
        AddToolButton("Customers", "customer", (s, e) => OpenChild<CustomersForm>());
        AddToolButton("Sales History", "receipt", (s, e) => OpenChild<TransactionsForm>());
        AddToolButton("Receive Stock", "restock", (s, e) => OpenChild<RestockForm>());
        AddToolButton("Reports", "report", (s, e) => OpenChild<ReportsForm>());
        _toolbar.Items.Add(new ToolStripSeparator());
        AddToolButton("Settings", "settings", (s, e) => OpenChild<SettingsForm>());
    }

    private void AddToolButton(string text, string iconKey, EventHandler onClick)
    {
        ToolStripButton button = new ToolStripButton(text, Theme.NavIcon(iconKey, 16, Theme.Ink));
        button.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        button.ImageAlign = ContentAlignment.MiddleLeft;
        button.TextAlign = ContentAlignment.MiddleRight;
        button.Padding = new Padding(4, 2, 8, 2);
        button.Click += onClick;
        _toolbar.Items.Add(button);
    }

    private Panel BuildAppBar()
    {
        Panel bar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Padding = new Padding(24, 10, 24, 6),
            Margin = Padding.Empty
        };
        bar.Paint += (sender, e) =>
        {
            using Pen pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1);
        };

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        FlowLayoutPanel brand = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        Button menuBtn = new Button
        {
            Text = "☰",
            Font = Theme.UiFont,
            ForeColor = Theme.Ink,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            Size = new Size(36, 36),
            Margin = new Padding(0, 6, 8, 0)
        };
        menuBtn.FlatAppearance.BorderSize = 0;
        menuBtn.Click += (s, e) => ToggleSidebar();
        Label brandLabel = new Label
        {
            Text = "NexaMart POS",
            Font = Theme.SectionFont,
            ForeColor = Theme.Maroon,
            AutoSize = true,
            Margin = new Padding(0, 13, 0, 0)
        };
        brand.Controls.Add(menuBtn);
        brand.Controls.Add(brandLabel);

        TableLayoutPanel titleStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = new Padding(10, 0, 10, 0)
        };
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _pageTitle.Font = Theme.Sans(18F, FontStyle.Bold);
        _pageTitle.AutoEllipsis = true;
        _pageTitle.ForeColor = Theme.Ink;
        _pageTitle.AutoSize = false;
        _pageTitle.Dock = DockStyle.Fill;
        _pageTitle.TextAlign = ContentAlignment.MiddleLeft;
        _pageTitle.Margin = Padding.Empty;
        _pageSubtitle.Font = Theme.SmallFont;
        _pageSubtitle.ForeColor = Theme.Muted;
        _pageSubtitle.AutoEllipsis = true;
        _pageSubtitle.AutoSize = false;
        _pageSubtitle.Dock = DockStyle.Fill;
        _pageSubtitle.TextAlign = ContentAlignment.MiddleLeft;
        _pageSubtitle.Margin = Padding.Empty;
        titleStack.Controls.Add(_pageTitle, 0, 0);
        titleStack.Controls.Add(_pageSubtitle, 0, 1);

        FlowLayoutPanel actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 450,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = false,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        Button newSale = Theme.ActionButton(LocaleService.T("main.new_sale", "+ New Sale"), "add", true);
        newSale.Image = null;
        newSale.BackColor = Theme.Maroon;
        newSale.FlatAppearance.BorderColor = Theme.MaroonDark;
        newSale.FlatAppearance.MouseOverBackColor = Theme.MaroonDark;
        newSale.FlatAppearance.MouseDownBackColor = Theme.MaroonDark;
        newSale.Font = Theme.TouchFont;
        newSale.AutoSize = false;
        newSale.Size = new Size(174, 48);
        newSale.Margin = new Padding(8, 6, 0, 0);
        newSale.Click += (s, e) => OpenChild<POSForm>();

        Label identity = new Label
        {
            Text = AppSession.DisplayName + "  ·  " + AppSession.Role,
            Width = 132,
            Height = 42,
            Font = Theme.SmallFont,
            ForeColor = Theme.Ink,
            BackColor = Theme.PaperAlt,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true,
            Margin = new Padding(8, 9, 0, 0)
        };

        Button signOut = new Button
        {
            Text = LocaleService.T("main.sign_out", "Sign out"),
            Font = Theme.SmallFont,
            AutoSize = false,
            Size = new Size(76, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Paper,
            ForeColor = Theme.Muted,
            Cursor = Cursors.Hand,
            Margin = new Padding(8, 9, 0, 0)
        };
        signOut.FlatAppearance.BorderColor = Theme.Border;
        signOut.Click += (s, e) => RequestSignOut();

        actions.Controls.Add(newSale);
        actions.Controls.Add(identity);
        actions.Controls.Add(signOut);

        layout.Controls.Add(brand, 0, 0);
        layout.Controls.Add(titleStack, 1, 0);
        layout.Controls.Add(actions, 2, 0);
        bar.Controls.Add(layout);
        return bar;
    }


    private void ToggleSidebar()
    {
        _collapsed = !_collapsed;
        if (_sidebar != null)
            _sidebar.Width = _collapsed ? SidebarCollapsedWidth : SidebarExpandedWidth;
    }

    private void RequestSignOut()
    {
        if (MessageBox.Show(
                LocaleService.T("main.sign_out_confirm", "Sign out of NexaMart POS on this terminal?"),
                LocaleService.T("main.sign_out", "Sign out"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        SignOutRequested = true;
        Close();
    }

    private Panel BuildSidebar()
    {
        Panel sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Nav };

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Nav,
            Padding = new Padding(14, 16, 14, 12),
            Margin = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));

        layout.Controls.Add(BuildBrand(), 0, 0);

        FlowLayoutPanel nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Theme.Nav,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        nav.Controls.Add(NavSection(LocaleService.T("nav.workspace", "Workspace"), 8));
        nav.Controls.Add(NavItem("dashboard", LocaleService.T("nav.dashboard", "Dashboard"), "dashboard", (s, e) => OpenChild<DashboardForm>()));
        nav.Controls.Add(NavItem("pos", LocaleService.T("nav.pos", "New Sale"), "sale", (s, e) => OpenChild<POSForm>()));
        nav.Controls.Add(NavItem("products", LocaleService.T("nav.products", "Products"), "product", (s, e) => OpenChild<ProductsForm>()));
        nav.Controls.Add(NavItem("customers", LocaleService.T("nav.customers", "Customers"), "customer", (s, e) => OpenChild<CustomersForm>()));
        nav.Controls.Add(NavItem("sales", LocaleService.T("nav.sales", "Sales History"), "receipt", (s, e) => OpenChild<TransactionsForm>()));
        Button reportsNav = NavItem("reports", LocaleService.T("nav.reports", "Reports"), "report", (s, e) => OpenChild<ReportsForm>());
        reportsNav.Visible = AppSession.IsAdmin;
        nav.Controls.Add(reportsNav);

        nav.Controls.Add(NavSection(LocaleService.T("nav.inventory", "Inventory"), 18));
        nav.Controls.Add(NavItem("restock", LocaleService.T("nav.restock", "Receive Stock"), "restock", (s, e) => OpenChild<RestockForm>()));
        nav.Controls.Add(NavItem("shifts", LocaleService.T("nav.shifts", "Shifts / Drawer"), "report", (s, e) => OpenChild<ShiftForm>()));
        nav.Controls.Add(NavItem("promotions", LocaleService.T("nav.promotions", "Promotions"), "add", (s, e) => OpenChild<PromotionsForm>()));
        nav.Controls.Add(NavItem("stockcount", LocaleService.T("nav.stockcount", "Stock Count"), "restock", (s, e) => OpenChild<StockCountForm>()));

        nav.Controls.Add(NavSection(LocaleService.T("nav.support", "Support"), 18));
        nav.Controls.Add(NavItem("settings", LocaleService.T("nav.settings", "Settings"), "settings", (s, e) => OpenChild<SettingsForm>()));
        nav.Controls.Add(NavItem("help", LocaleService.T("nav.userguide", "User Guide"), "help", (s, e) => new HelpForm().ShowDialog(this)));
        nav.Controls.Add(NavItem("exit", LocaleService.T("nav.exit", "Exit"), "exit", (s, e) => Close()));
        layout.Controls.Add(nav, 0, 1);

        layout.Controls.Add(BuildSidebarFooter(), 0, 2);
        sidebar.Controls.Add(layout);
        return sidebar;
    }

    private static Panel BuildBrand()
    {
        Panel brand = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Nav, Margin = Padding.Empty };

        Panel mark = new Panel { Location = new Point(0, 2), Size = new Size(40, 40), BackColor = Theme.Accent };
        mark.Paint += (sender, e) =>
        {
            using Font font = Theme.Sans(18F, FontStyle.Bold);
            using StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Graphics.DrawString("N", font, Brushes.White, new RectangleF(0, 0, mark.Width, mark.Height), format);
        };

        Label wordmark = new Label
        {
            Text = "NEXAMART",
            Font = Theme.Sans(12.5F, FontStyle.Bold),
            ForeColor = Theme.NavText,
            Location = new Point(50, 2),
            Size = new Size(146, 26),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        Label caption = new Label
        {
            Text = "RETAIL POS",
            Font = Theme.Sans(7F, FontStyle.Bold),
            ForeColor = Theme.NavMuted,
            Location = new Point(52, 28),
            Size = new Size(142, 16),
            AutoSize = false
        };
        Label rule = new Label
        {
            Text = string.Empty,
            BackColor = Color.FromArgb(78, 84, 68),
            Location = new Point(0, 56),
            Size = new Size(196, 1)
        };

        brand.Controls.AddRange(new Control[] { mark, wordmark, caption, rule });
        return brand;
    }

    private static Label NavSection(string text, int topGap)
    {
        return new Label
        {
            Text = text.ToUpperInvariant(),
            Font = Theme.Sans(7.5F, FontStyle.Bold),
            ForeColor = Theme.NavMuted,
            Margin = new Padding(4, topGap, 0, 8),
            AutoSize = true
        };
    }

    private Button NavItem(string key, string text, string iconKey, EventHandler handler)
    {
        Button button = new Button
        {
            Text = "  " + text,
            Image = Theme.NavIcon(iconKey, 18, Theme.NavInactive),
            ImageAlign = ContentAlignment.MiddleLeft,
            TextAlign = ContentAlignment.MiddleLeft,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            Font = Theme.NavFont,
            BackColor = Theme.Nav,
            ForeColor = Theme.NavInactive,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(196, 42),
            Margin = new Padding(0, 0, 0, 3),
            Padding = new Padding(10, 0, 8, 0),
            Cursor = Cursors.Hand,
            TabStop = true,
            FlatAppearance =
            {
                BorderSize = 0,
                MouseOverBackColor = Theme.NavElevated,
                MouseDownBackColor = Theme.NavElevated
            }
        };
        button.Click += (s, e) =>
        {
            handler(s, e);
            if (_navButtons.ContainsKey(key)) SetActiveNav(key);
        };
        _navButtons[key] = button;
        _navIconKeys[key] = iconKey;
        return button;
    }

    private void SetActiveNav(string key)
    {
        foreach (KeyValuePair<string, Button> pair in _navButtons)
        {
            bool active = pair.Key == key;
            pair.Value.BackColor = active ? Theme.Maroon : Theme.Nav;
            pair.Value.ForeColor = active ? Color.White : Theme.NavInactive;
            pair.Value.Font = active ? Theme.NavFontBold : Theme.NavFont;
            pair.Value.Image = Theme.NavIcon(_navIconKeys[pair.Key], 18, active ? Color.White : Theme.NavInactive);
        }
    }

    private static Panel BuildSidebarFooter()
    {
        Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Nav, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 0) };
        Panel card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.NavElevated,
            Padding = new Padding(10, 8, 10, 8),
            Margin = Padding.Empty
        };
        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.NavElevated,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.Controls.Add(new Label
        {
            Text = AppSession.CashierName + "  ·  " + AppSession.Role,
            Font = Theme.Sans(9F, FontStyle.Bold),
            ForeColor = Theme.NavText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = LocaleService.T("main.counter_shift_open", "Main counter  |  Shift open"),
            Font = Theme.SmallFont,
            ForeColor = Theme.NavInactive,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        }, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = LocaleService.T("main.local_db_file", "Local SQLite  |  nexamart.db"),
            Font = Theme.SmallFont,
            ForeColor = Theme.NavInactive,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = Padding.Empty
        }, 0, 2);
        card.Controls.Add(layout);
        footer.Controls.Add(card);
        return footer;
    }

    private Panel BuildTopBar()
    {
        Panel top = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Padding = new Padding(24, 10, 24, 10),
            Margin = Padding.Empty
        };
        top.Paint += (sender, e) =>
        {
            using Pen pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, top.Height - 1, top.Width, top.Height - 1);
        };

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        TableLayoutPanel titleStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _pageTitle.Text = LocaleService.T("nav.dashboard", "Dashboard");
        _pageTitle.Font = Theme.Sans(21F, FontStyle.Bold);
        _pageTitle.ForeColor = Theme.Ink;
        _pageTitle.AutoSize = false;
        _pageTitle.Dock = DockStyle.Fill;
        _pageTitle.TextAlign = ContentAlignment.MiddleLeft;
        _pageTitle.Margin = Padding.Empty;

        _pageSubtitle.Text = LocaleService.T("subtitle.dashboard", "Today at a glance");
        _pageSubtitle.Font = Theme.BodyFont;
        _pageSubtitle.ForeColor = Theme.Muted;
        _pageSubtitle.AutoSize = false;
        _pageSubtitle.Dock = DockStyle.Fill;
        _pageSubtitle.TextAlign = ContentAlignment.MiddleLeft;
        _pageSubtitle.Margin = Padding.Empty;

        titleStack.Controls.Add(_pageTitle, 0, 0);
        titleStack.Controls.Add(_pageSubtitle, 0, 1);

        _topDate.Font = Theme.SmallFont;
        _topDate.ForeColor = Theme.Muted;
        _topDate.Text = DateTime.Now.ToString("ddd, dd MMM yyyy");
        _topDate.AutoSize = false;
        _topDate.Width = 156;
        _topDate.Height = 24;
        _topDate.TextAlign = ContentAlignment.MiddleRight;
        _topDate.Margin = new Padding(16, 22, 0, 0);

        Button newSale = Theme.ActionButton("New Sale", "sale", true);
        newSale.Margin = new Padding(16, 8, 0, 0);
        newSale.Click += (s, e) => OpenChild<POSForm>();

        FlowLayoutPanel actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Paper,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        actions.Controls.Add(newSale);
        actions.Controls.Add(_topDate);

        layout.Controls.Add(titleStack, 0, 0);
        layout.Controls.Add(actions, 1, 0);
        top.Controls.Add(layout);
        return top;
    }

    private void BuildStatusBar()
    {
        _statusStrip.Font = Theme.SmallFont;
        _statusStrip.BackColor = Theme.PaperAlt;
        _statusStrip.ForeColor = Theme.Muted;
        _statusStrip.SizingGrip = false;
        _statusStrip.Padding = new Padding(20, 0, 20, 0);

        _statusText.Text = LocaleService.T("main.ready", "Ready");
        _statusText.Font = Theme.SmallFont;
        _statusText.ForeColor = Theme.Muted;
        _statusText.Spring = true;
        _statusText.TextAlign = ContentAlignment.MiddleLeft;

        ToolStripStatusLabel database = new ToolStripStatusLabel(
            LocaleService.T("main.local_db", "Local database  |  SQLite"))
        {
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted
        };

        _statusDate.Text = LocaleService.FormatDate(DateTime.Now);
        _statusDate.Font = Theme.SmallFont;
        _statusDate.ForeColor = Theme.Muted;

        _clock.Font = Theme.SectionFont;
        _clock.ForeColor = Theme.Primary;
        _clock.Text = LocaleService.FormatTime(DateTime.Now);

        _statusStrip.Items.AddRange(new ToolStripItem[]
        {
            _statusText, database, _statusDate, _clock
        });
    }

    private void UpdateClock()
    {
        _clock.Text = LocaleService.FormatTime(DateTime.Now);
        _statusDate.Text = LocaleService.FormatDate(DateTime.Now);
        _topDate.Text = LocaleService.FormatDate(DateTime.Now);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.N:
                OpenChild<POSForm>();
                return true;
            case Keys.Control | Keys.P:
                OpenChild<ProductsForm>();
                return true;
            case Keys.Control | Keys.R:
                OpenChild<RestockForm>();
                return true;
            case Keys.Control | Keys.H:
                OpenChild<TransactionsForm>();
                return true;
            case Keys.Control | Keys.U:
                OpenChild<CustomersForm>();
                return true;
            case Keys.Control | Keys.G:
                OpenChild<ReportsForm>();
                return true;
            case Keys.F1:
                new HelpForm().ShowDialog(this);
                return true;
            case Keys.Control | Keys.S:
                ToggleSidebar();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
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
