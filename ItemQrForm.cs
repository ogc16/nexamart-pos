namespace NexaMartPOS;

public partial class ItemQrForm : Form
{
    private readonly Product _product;

    public ItemQrForm(Product product)
    {
        InitializeComponent();
        Text = "Item QR";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        Width = 400;
        Height = 300;
        _product = product;
    }

    private void InitializeComponent()
    {
        var flowLayoutPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(20) };
        var label = new Label { Text = "Item QR Placeholder", Dock = DockStyle.Top, AutoSize = true };
        flowLayoutPanel.Controls.Add(label);
        Controls.Add(flowLayoutPanel);
    }
}