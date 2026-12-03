using System;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class AgreementForm : Form
{
    public AgreementForm()
    {
        Text = LocaleService.T("agreement.title", "NexaMart POS - Terms and Agreements");
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(760, 640);
        BackColor = Theme.Background;
        Font = Theme.UiFont;
        Icon = Theme.AppIcon;

        Controls.Add(BuildFooter());
        Controls.Add(BuildBody());
        Controls.Add(BuildHeader());
    }

    private Control BuildHeader()
    {
        Panel header = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Theme.PrimaryDark, Padding = new Padding(24, 18, 24, 12) };
        Label title = new Label
        {
            Text = LocaleService.T("agreement.heading", "Terms and Agreements"),
            Font = Theme.Sans(22F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 16)
        };
        Label subtitle = new Label
        {
            Text = LocaleService.T("agreement.subtitle", "Please review and accept before using NexaMart POS on this installation."),
            Font = Theme.SmallFont,
            ForeColor = Color.FromArgb(210, 228, 245),
            AutoSize = true,
            Location = new Point(26, 54)
        };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        return header;
    }

    private Control BuildBody()
    {
        Panel body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 12), BackColor = Theme.Background };

        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(0);

        TextBox terms = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = Theme.Ink,
            Font = Theme.Sans(10F),
            Text = LocaleService.T("agreement.body", TermsText),
            Margin = Padding.Empty
        };

        Label note = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            Text = LocaleService.T("agreement.note", "By selecting Accept, you confirm that you are authorized to use this POS installation and agree to these terms."),
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 16, 0),
            BackColor = Theme.PaperAlt
        };

        card.Controls.Add(terms);
        card.Controls.Add(note);
        body.Controls.Add(card);
        return body;
    }

    private Control BuildFooter()
    {
        Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 72, BackColor = Theme.Paper, Padding = new Padding(20, 14, 20, 14) };

        Button decline = Theme.ActionButton(LocaleService.T("agreement.decline", "Decline"), "delete", false);
        decline.AutoSize = false;
        decline.Size = new Size(130, 42);
        decline.Dock = DockStyle.Right;
        decline.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        Button accept = Theme.ActionButton(LocaleService.T("agreement.accept", "Accept & Continue"), "save", true);
        accept.AutoSize = false;
        accept.Size = new Size(190, 42);
        accept.Dock = DockStyle.Right;
        accept.Margin = new Padding(0, 0, 10, 0);
        accept.Click += (s, e) =>
        {
            SaveAcceptance();
            DialogResult = DialogResult.OK;
            Close();
        };

        Panel spacer = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = Theme.Paper };
        footer.Controls.Add(decline);
        footer.Controls.Add(spacer);
        footer.Controls.Add(accept);
        return footer;
    }

    private static void SaveAcceptance()
    {
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        LocaleService.SaveSettings(new[]
        {
            new System.Collections.Generic.KeyValuePair<string, string>("TermsAccepted", "1"),
            new System.Collections.Generic.KeyValuePair<string, string>("TermsAcceptedAt", now),
            new System.Collections.Generic.KeyValuePair<string, string>("TermsVersion", "1.0")
        });
    }

    private const string TermsText = @"NEXAMART POS - TERMS AND AGREEMENTS

Last updated: 2026-12-03

Please read these terms carefully before using NexaMart POS. By clicking ""Accept & Continue"", you agree to be bound by these terms for this installation.

1. LICENSE AND USE
NexaMart POS is provided for legitimate point-of-sale, inventory, customer, and reporting operations. You are responsible for ensuring that your use of the software complies with applicable laws, tax rules, and business regulations in your location.

2. LOCAL DATA STORAGE
NexaMart POS stores data locally on this device in a SQLite database (including sales, products, customers, users, and settings). You are responsible for securing the device, controlling user access, and maintaining backups.

3. USER ACCOUNTS AND SECURITY
You are responsible for managing cashier/admin accounts, PINs, and physical access to the terminal. Do not share admin credentials. Administrative actions such as stock overrides and restricted reports should be limited to authorized personnel.

4. PAYMENTS AND RECEIPTS
The software records payment information entered at checkout for business records. You are responsible for verifying payment amounts, tendered values, change due, refunds, and receipt accuracy before completing transactions.

5. TAXES, PRICING, AND COMPLIANCE
Tax rates, currency settings, prices, discounts, and receipt details are configurable. You are responsible for confirming that configured values are correct for your business and jurisdiction.

6. NO WARRANTY
NexaMart POS is provided ""as is"" without warranties of any kind, to the extent permitted by law. The developers and distributors are not liable for data loss, business interruption, incorrect configuration, or indirect damages arising from use of the software.

7. UPDATES AND CHANGES
Features, policies, and software behavior may change in future versions. Continued use after updates may require reviewing updated terms.

8. ACCEPTANCE
If you do not agree to these terms, select Decline and do not use this installation.
";
}