using System;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class AgreementForm : Form
{
    public AgreementForm()
    {
        this.FormBorderStyle = FormBorderStyle.None;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Theme.Background;
        this.TopMost = true;
        this.Padding = new Padding(20);

        var mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Paper,
            Padding = new Padding(0)
        };

        var card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(card);

        var label = new Label
        {
            Text = "Welcome to NexaMart POS",
            Font = Theme.HeadingFont,
            ForeColor = Theme.Ink,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Margin = new Padding(24, 24, 24, 12)
        };
        card.Controls.Add(label);

        var termsLabel = new Label
        {
            Text = "By clicking Accept, you agree to the terms of use and privacy policy.",
            Font = Theme.BodyFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, 24)
        };
        card.Controls.Add(termsLabel);

        var acceptBtn = new Button
        {
            Text = "Accept",
            Font = Theme.TouchFont,
            ForeColor = Color.White,
            BackColor = Theme.Maroon,
            Dock = DockStyle.Bottom,
            DialogResult = DialogResult.OK,
            Margin = new Padding(24, 0, 12, 24)
        };
        acceptBtn.FlatStyle = FlatStyle.Flat;
        acceptBtn.FlatAppearance.BorderSize = 0;

        var rejectBtn = new Button
        {
            Text = "Reject",
            Font = Theme.TouchFont,
            ForeColor = Color.White,
            BackColor = Theme.Danger,
            Dock = DockStyle.Bottom,
            DialogResult = DialogResult.Cancel,
            Margin = new Padding(12, 0, 24, 24)
        };
        rejectBtn.FlatStyle = FlatStyle.Flat;
        rejectBtn.FlatAppearance.BorderSize = 0;

        card.Controls.Add(acceptBtn);
        card.Controls.Add(rejectBtn);

        this.AcceptButton = acceptBtn;
        this.CancelButton = rejectBtn;

        this.Controls.Add(mainPanel);

        this.MinimumSize = new Size(400, 320);
        this.MaximumSize = new Size(600, 400);
    }
}
