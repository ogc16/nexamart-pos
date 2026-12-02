using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

namespace NexaMartPOS;

/// <summary>
/// Single source of truth for money, date, tax and shop identity formatting.
/// Values are seeded in the local SQLite Settings table and can be changed
/// without touching the receipt or checkout code.
/// </summary>
public static class LocaleService
{
    private static readonly CultureInfo Culture = ResolveCulture();

    public static string ShopName { get; private set; } = "NexaMart";
    public static string TaxId { get; private set; } = "00000000";
    public static string Address { get; private set; } = "Nairobi, Kenya";
    public static string Phone { get; private set; } = "+254 700 000 000";
    public static string CurrencySymbol { get; private set; } = "KSh";
    public static string CurrencyCode { get; private set; } = "KES";
    public static decimal TaxRate { get; private set; } = 0.16m;
    public static string ReceiptFooter { get; private set; } = "Thank You";
    public static bool LoyaltyEnabled { get; private set; } = true;
    public static decimal LoyaltyPointValue { get; private set; } = 1m;
    public static IReadOnlyList<string> PaymentMethods { get; private set; } =
        new[] { "Cash", "Mobile Money", "Card", "EBT/SNAP", "Store Credit", "Bank Transfer" };

    public static string TaxLabel =>
        "VAT " + (TaxRate * 100m).ToString("0.##", Culture) + "%";

    public static string Money(decimal value) => CurrencySymbol + " " + MoneyPlain(value);

    public static string MoneyPlain(decimal value) => value.ToString("N2", Culture);

    public static string Money0(decimal value) => CurrencySymbol + " " + value.ToString("N0", Culture);

    public static string FormatDate(DateTime value) => value.ToString("dd MMM yyyy", Culture);

    public static string FormatDateTime(DateTime value) => value.ToString("dd MMM yyyy HH:mm", Culture);

    public static string FormatTime(DateTime value) => value.ToString("HH:mm:ss", Culture);

    public static string FormatQuantity(int value) => value.ToString("N0", Culture);

    public static void Reload()
    {
        try
        {
            DataTable table = Database.Query("SELECT Key, Value FROM Settings");
            foreach (DataRow row in table.Rows)
            {
                string key = Convert.ToString(row["Key"]);
                string value = Convert.ToString(row["Value"]);
                Apply(key, value);
            }
        }
        catch
        {
            // Defaults above keep the till usable even before Settings exists.
        }
    }

    private static void Apply(string key, string value)
    {
        switch (key)
        {
            case "ShopName":
                if (!string.IsNullOrWhiteSpace(value)) ShopName = value.Trim();
                break;
            case "TaxId":
                TaxId = value?.Trim() ?? string.Empty;
                break;
            case "Address":
                Address = value?.Trim() ?? string.Empty;
                break;
            case "Phone":
                Phone = value?.Trim() ?? string.Empty;
                break;
            case "CurrencySymbol":
                if (!string.IsNullOrWhiteSpace(value)) CurrencySymbol = value.Trim();
                break;
            case "CurrencyCode":
                if (!string.IsNullOrWhiteSpace(value)) CurrencyCode = value.Trim();
                break;
            case "TaxRate":
                if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal rate) &&
                    rate >= 0 && rate < 1)
                    TaxRate = rate;
                break;
            case "ReceiptFooter":
                if (!string.IsNullOrWhiteSpace(value)) ReceiptFooter = value.Trim();
                break;
            case "PaymentMethods":
                List<string> methods = new List<string>();
                foreach (string part in (value ?? string.Empty).Split(','))
                {
                    string method = part.Trim();
                    if (method.Length > 0 && !methods.Contains(method)) methods.Add(method);
                }
                if (methods.Count > 0) PaymentMethods = methods;
                break;
            case "LoyaltyEnabled":
                LoyaltyEnabled = value is null || !decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal enabledValue) || enabledValue != 0;
                break;
            case "LoyaltyPointValue":
                LoyaltyPointValue = decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal pointValue) && pointValue > 0
                    ? Math.Round(pointValue, 2)
                    : 1m;
                break;
        }
    }

    private static CultureInfo ResolveCulture()
    {
        try
        {
            return CultureInfo.GetCultureInfo("en-KE");
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.CurrentCulture;
        }
    }
}
