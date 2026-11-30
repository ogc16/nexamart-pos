using System;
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
        foreach (string argument in args)
        {
            if (argument.StartsWith("--capture=", StringComparison.OrdinalIgnoreCase))
                captureDirectory = argument.Substring("--capture=".Length);
        }

        Application.Run(new MainForm(captureDirectory));
    }
}
