using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

internal static class Program
{
    private static readonly object LogLock = new();

    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);

        Application.ThreadException += OnUiThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        try
        {
            Database.Initialize();
            LocaleService.Reload();
        }
        catch (Exception exception)
        {
            LogException(exception);
            MessageBox.Show(
                LocaleService.T("program.db_init_error", "The database could not be initialised:\n\n") + exception.Message,
                LocaleService.T("program.startup_error_title", "NexaMart POS - Startup Error"),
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

        if (captureDirectory == null && !HasAcceptedTerms())
        {
            using var agreement = new AgreementForm();
            if (agreement.ShowDialog() != DialogResult.OK) return;
        }

        using var splash = new SplashScreen();
        splash.Show();
        Application.DoEvents();
        Thread.Sleep(1500);
        splash.Close();

        while (true)
        {
            // Capture mode runs unattended, so it signs in as the seeded Admin.
            if (captureDirectory == null)
            {
                using var login = new LoginForm();
                if (login.ShowDialog() != DialogResult.OK) return;
            }

            using var main = new MainForm(captureDirectory);
            Application.Run(main);
            if (!main.SignOutRequested) return;

            AppSession.Reset();
        }
    }

    private static void OnUiThreadException(object sender, ThreadExceptionEventArgs e)
    {
        Exception exception = e.Exception ?? new InvalidOperationException("Unknown UI thread exception.");
        LogException(exception);
        ShowFatalError(exception);
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Exception exception = e.ExceptionObject is Exception typed
            ? typed
            : new InvalidOperationException("Unhandled terminating exception: " + e.ExceptionObject);
        LogException(exception);
        ShowFatalError(exception);
        try
        {
            // Best effort: stop the message loop after surfacing the error.
            Application.OpenForms[0]?.Close();
            Application.Exit();
        }
        catch
        {
            // Ignore secondary failures while shutting down after a crash.
        }
    }

    private static void ShowFatalError(Exception exception)
    {
        try
        {
            MessageBox.Show(
                LocaleService.T("program.unexpected_error", "An unexpected error occurred in NexaMart POS.\n\n") + exception,
                LocaleService.T("program.unexpected_error_title", "NexaMart POS - Unexpected Error"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch
        {
            // Never let error reporting itself crash the process.
        }
    }

    internal static void LogException(Exception exception)
    {
        try
        {
            string logDirectory = Path.Combine(AppContext.BaseDirectory, "Data", "Logs");
            Directory.CreateDirectory(logDirectory);
            string logPath = Path.Combine(logDirectory, "error-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
            lock (LogLock)
            {
                File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + exception.ToString() + Environment.NewLine);
            }
        }
        catch
        {
            // Logging must never take the app down.
        }
    }

    private static bool HasAcceptedTerms()
    {
        try
        {
            object value = Database.Scalar("SELECT Value FROM Settings WHERE Key='TermsAccepted' LIMIT 1");
            string text = Convert.ToString(value)?.Trim();
            return text == "1" || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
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
