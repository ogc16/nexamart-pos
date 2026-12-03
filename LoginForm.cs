using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NexaMartPOS;

/// <summary>
/// Local PIN sign-in shown before the workspace opens (and again on sign-out).
/// </summary>
public sealed class LoginForm : Form
{
    private readonly TextBox _username = new TextBox { Font = Theme.Sans(11F), Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly TextBox _pin = new TextBox { Font = Theme.Sans(11F), Dock = DockStyle.Fill, UseSystemPasswordChar = true, MaxLength = 12, Margin = Padding.Empty };
    private readonly Label _error = new Label { Text = "", Font = Theme.SmallFont, ForeColor = Theme.Danger, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty };

    public UserAccount User { get; private set; }

    public LoginForm()
    {
        Text = LocaleService.T("login.title", "NexaMart POS - Sign In");
        Icon = Theme.AppIcon;
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        ClientSize = new Size(520, 560);
        BuildInterface();

        Shown += (s, e) =>
        {
            _username.Focus();
            _username.SelectAll();
        };
    }

    private void BuildInterface()
    {
        TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Theme.Background, Margin = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildBody(), 0, 1);
        root.Controls.Add(BuildFooter(), 0, 2);
        Controls.Add(root);
    }

    private Control BuildHeader()
    {
        Panel header = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        header.Paint += (s, e) =>
        {
            using LinearGradientBrush brush = new LinearGradientBrush(header.ClientRectangle, Theme.PrimaryDark, Theme.Primary, LinearGradientMode.Horizontal);
            e.Graphics.FillRectangle(brush, header.ClientRectangle);
        };

        Panel mark = new Panel { Location = new Point(26, 24), Size = new Size(48, 48), BackColor = Color.FromArgb(60, 255, 255, 255) };
        mark.Controls.Add(new Label
        {
            Text = "N",
            Font = Theme.Sans(22F, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        });

        Label brand = new Label { Text = "NEXAMART", Font = Theme.Sans(18F, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, Location = new Point(88, 24), AutoSize = true };
        Label caption = new Label { Text = LocaleService.T("login.caption", "RETAIL POS   ·   SECURE SIGN IN"), Font = Theme.SmallFont, ForeColor = Color.FromArgb(210, 228, 245), BackColor = Color.Transparent, Location = new Point(90, 55), AutoSize = true };
        header.Controls.AddRange(new Control[] { mark, brand, caption });
        return header;
    }

    private Control BuildBody()
    {
        Panel body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(24, 20, 24, 12) };
        Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 18, 20, 16) };

        TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 12, Margin = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label heading = new Label { Text = LocaleService.T("login.welcome", "Welcome back"), Font = Theme.Sans(15F, FontStyle.Bold), ForeColor = Theme.Ink, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty };
        Label subtitle = new Label { Text = LocaleService.T("login.subtitle", "Sign in with your cashier account to open the till."), Font = Theme.SmallFont, ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty };
        Label userLabel = new Label { Text = LocaleService.T("login.username", "USERNAME"), Font = Theme.SectionFont, ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, Margin = Padding.Empty };
        Label pinLabel = new Label { Text = LocaleService.T("login.pin", "PIN"), Font = Theme.SectionFont, ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, Margin = Padding.Empty };

        _username.Text = "admin";
        _username.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _pin.Focus(); } };
        _pin.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AttemptSignIn(); } };

        TableLayoutPanel actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72f));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));

        Button signIn = new Button
        {
            Text = LocaleService.T("login.signin", "SIGN IN"),
            Dock = DockStyle.Fill,
            Font = Theme.TouchFont,
            BackColor = Theme.Primary,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 2, 8, 2),
            Cursor = Cursors.Hand
        };
        signIn.FlatAppearance.BorderSize = 0;
        signIn.FlatAppearance.MouseOverBackColor = Theme.PrimaryDark;
        signIn.FlatAppearance.MouseDownBackColor = Theme.PrimaryDark;
        signIn.Click += (s, e) => AttemptSignIn();

        Button exit = new Button
        {
            Text = LocaleService.T("login.exit", "Exit"),
            Dock = DockStyle.Fill,
            Font = Theme.UiFont,
            BackColor = Theme.Paper,
            ForeColor = Theme.Muted,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 2, 0, 2),
            Cursor = Cursors.Hand
        };
        exit.FlatAppearance.BorderColor = Theme.Border;
        exit.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        actions.Controls.Add(signIn, 0, 0);
        actions.Controls.Add(exit, 1, 0);

        Label hint = new Label
        {
            Text = LocaleService.T("login.hint", "First run defaults:  admin / 1234   ·   cashier / 1111   (PINs are stored hashed)"),
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = Padding.Empty
        };

        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(subtitle, 0, 1);
        layout.Controls.Add(userLabel, 0, 3);
        layout.Controls.Add(_username, 0, 4);
        layout.Controls.Add(pinLabel, 0, 6);
        layout.Controls.Add(_pin, 0, 7);
        layout.Controls.Add(_error, 0, 8);
        layout.Controls.Add(actions, 0, 9);
        layout.Controls.Add(hint, 0, 10);

        card.Controls.Add(layout);
        body.Controls.Add(card);
        return body;
    }

    private Control BuildFooter()
    {
        return new Label
        {
            Text = LocaleService.T("login.footer", "Offline-first POS   ·   Local SQLite   ·   Nothing leaves this device"),
            Dock = DockStyle.Fill,
            Font = Theme.TinyFont,
            ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Theme.Background,
            Margin = Padding.Empty
        };
    }

    private void AttemptSignIn()
    {
        _error.Text = "";
        string username = (_username.Text ?? string.Empty).Trim();
        string pin = _pin.Text ?? string.Empty;

        if (username.Length == 0) { _error.Text = LocaleService.T("login.err.username", "Enter your username."); _username.Focus(); return; }
        if (pin.Length == 0) { _error.Text = LocaleService.T("login.err.pin", "Enter your PIN."); _pin.Focus(); return; }

        UserAccount user = AuthService.Authenticate(username, pin);
        if (user == null)
        {
            _error.Text = LocaleService.T("login.err.invalid", "Invalid username or PIN. Try again.");
            _pin.Clear();
            _pin.Focus();
            return;
        }

        User = user;
        AppSession.SignIn(user);
        DialogResult = DialogResult.OK;
        Close();
    }
}
