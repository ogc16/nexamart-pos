using System;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public class SplashScreen : Form
{
    public SplashScreen()
    {
        this.FormBorderStyle = FormBorderStyle.None;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Theme.Background;
        this.TopMost = true;
        this.Icon = Theme.AppIcon;

        var label = new Label
        {
            Text = LocaleService.T("app.title", "NexaMart POS"),
            Font = Theme.DisplayFont,
            ForeColor = Theme.Ink,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        this.Controls.Add(label);
    }
}
