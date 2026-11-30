using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);

        try
        {
            Database.Initialize();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                "The database could not be initialised:\n\n" + exception.Message,
                "NexaMart POS - Startup Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        string captureDirectory = null;
        bool selfTest = false;
        foreach (string argument in args)
        {
            if (argument.StartsWith("--capture=", StringComparison.OrdinalIgnoreCase))
                captureDirectory = argument.Substring("--capture=".Length);
            if (string.Equals(argument, "--qrselftest", StringComparison.OrdinalIgnoreCase))
                selfTest = true;
        }

        if (selfTest)
        {
            RunQrSelfTest();
            return;
        }

        using var splash = new SplashScreen();
        splash.Show();
        Application.DoEvents();
        Thread.Sleep(1500);
        splash.Close();

        Application.Run(new MainForm(captureDirectory));
    }

    private static void RunQrSelfTest()
    {
        Product product = Database.GetProducts().FirstOrDefault();
        if (product == null) throw new InvalidOperationException("No products available for QR self-test.");

        string itemPayload = QrService.ItemPayload(product);
        using (Bitmap itemQr = QrService.Encode(itemPayload))
        {
            string decoded = QrService.Decode(itemQr);
            Console.WriteLine("ITEM  expected=" + itemPayload);
            Console.WriteLine("ITEM  decoded =" + decoded);
            if (decoded != itemPayload) throw new InvalidOperationException("Item QR round-trip failed.");
        }

        DataTable sales = Database.Query("SELECT * FROM Sales ORDER BY Id DESC LIMIT 1");
        if (sales.Rows.Count == 0) throw new InvalidOperationException("No sales available for QR self-test.");
        string receiptPayload = QrService.ReceiptPayload(sales.Rows[0]);
        using (Bitmap receiptQr = QrService.Encode(receiptPayload))
        {
            string decoded = QrService.Decode(receiptQr);
            Console.WriteLine("RECEIPT expected=" + receiptPayload);
            Console.WriteLine("RECEIPT decoded =" + decoded);
            if (decoded != receiptPayload) throw new InvalidOperationException("Receipt QR round-trip failed.");
        }
        Console.WriteLine("QR SELF-TEST PASSED");
    }
}
