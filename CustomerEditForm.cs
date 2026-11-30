namespace NexaMartPOS;

public partial class CustomerEditForm : Form
{
    private readonly Customer _customer;

    public CustomerEditForm()
    {
        InitializeComponent();
        Text = "Customer Edit";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        Width = 350;
        Height = 200;
        _customer = new Customer();
    }

    public CustomerEditForm(Customer customer)
    {
        InitializeComponent();
        Text = "Customer Edit";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        Width = 350;
        Height = 200;
        _customer = customer;
    }

    private void InitializeComponent()
    {
        var flowLayoutPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(20) };
        var label = new Label { Text = "Customer Edit Placeholder", Dock = DockStyle.Top, AutoSize = true };
        var okButton = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        flowLayoutPanel.Controls.Add(label);
        flowLayoutPanel.Controls.Add(okButton);
        Controls.Add(flowLayoutPanel);
    }
}