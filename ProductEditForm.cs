namespace NexaMartPOS;

public partial class ProductEditForm : Form
{
    private readonly Product _product;

    public ProductEditForm()
    {
        InitializeComponent();
        Text = "Product Edit";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        Width = 400;
        Height = 250;
        _product = null!;
    }

    public ProductEditForm(Product product)
    {
        InitializeComponent();
        Text = "Product Edit";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        Width = 400;
        Height = 250;
        _product = product;
    }

    private void InitializeComponent()
    {
        var flowLayoutPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(20) };
        var label = new Label { Text = "Product Edit Placeholder", Dock = DockStyle.Top, AutoSize = true };
        var okButton = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        flowLayoutPanel.Controls.Add(label);
        flowLayoutPanel.Controls.Add(okButton);
        Controls.Add(flowLayoutPanel);
    }
}