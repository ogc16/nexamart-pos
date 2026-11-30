namespace NexaMartPOS;

public partial class LoginForm : Form
{
    public LoginForm()
    {
        InitializeComponent();
        Text = "Login";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        Width = 300;
        Height = 150;
    }

    private void InitializeComponent()
    {
        var flowLayoutPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(20) };
        var label = new Label { Text = "Login Placeholder", Dock = DockStyle.Top, AutoSize = true };
        var okButton = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        okButton.Click += (s, e) => Close();
        flowLayoutPanel.Controls.Add(label);
        flowLayoutPanel.Controls.Add(okButton);
        Controls.Add(flowLayoutPanel);
    }
}