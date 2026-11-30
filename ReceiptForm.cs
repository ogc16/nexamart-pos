namespace NexaMartPOS;

public partial class ReceiptForm : Form
{
    private readonly string _invoice;

    public ReceiptForm(string invoice)
    {
        InitializeComponent();
        Text = "Receipt";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        Width = 600;
        Height = 400;
        _invoice = invoice;
    }

    private void InitializeComponent()
    {
        var flowLayoutPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(20) };
        var label = new Label { Text = "Receipt Placeholder", Dock = DockStyle.Top, AutoSize = true };
        flowLayoutPanel.Controls.Add(label);
        Controls.Add(flowLayoutPanel);
    }
}