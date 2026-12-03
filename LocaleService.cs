using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace NexaMartPOS;

/// <summary>
/// Single source of truth for money, date, tax and shop identity formatting.
/// Values are seeded in the local SQLite Settings table and can be changed
/// without touching the receipt or checkout code.
/// </summary>
public static class LocaleService
{
    private static CultureInfo _culture = ResolveFallbackCulture("en-KE");
    private static IReadOnlyList<LocaleOption> _locales = Array.Empty<LocaleOption>();
    private static Dictionary<string, string> _strings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private static string _explicitLanguageCode;
    public static event Action SettingsChanged;
    public static string LanguageCode { get; private set; } = "en";

    public static string ShopName { get; private set; } = "NexaMart";
    public static string TaxId { get; private set; } = "00000000";
    public static string Address { get; private set; } = "Nairobi, Kenya";
    public static string Phone { get; private set; } = "+254 700 000 000";
    public static string LocaleCode { get; private set; } = "en-KE";
    public static string CurrencySymbol { get; private set; } = "KSh";
    public static string CurrencyCode { get; private set; } = "KES";
    public static decimal TaxRate { get; private set; } = 0.16m;
    public static string ReceiptFooter { get; private set; } = "Thank You";
    public static bool LoyaltyEnabled { get; private set; } = true;
    public static decimal LoyaltyPointValue { get; private set; } = 1m;
    public static IReadOnlyList<string> PaymentMethods { get; private set; } =
        new[] { "Cash", "Mobile Money", "Card", "EBT/SNAP", "Store Credit", "Bank Transfer" };

    public static IReadOnlyList<LocaleOption> AvailableLocales
    {
        get
        {
            if (_locales.Count == 0) LoadLocales();
            return _locales;
        }
    }

    public static string TaxLabel =>
        "VAT " + (TaxRate * 100m).ToString("0.##", _culture) + "%";

    public static string Money(decimal value) => CurrencySymbol + " " + MoneyPlain(value);

    public static string MoneyPlain(decimal value) => value.ToString("N2", _culture);

    public static string Money0(decimal value) => CurrencySymbol + " " + value.ToString("N0", _culture);

    public static string FormatDate(DateTime value) => value.ToString("dd MMM yyyy", _culture);

    public static string FormatDateTime(DateTime value) => value.ToString("dd MMM yyyy HH:mm", _culture);

    public static string FormatTime(DateTime value) => value.ToString("HH:mm:ss", _culture);

    public static string FormatQuantity(int value) => value.ToString("N0", _culture);

    public static string T(string key, string fallback = "")
    {
        if (string.IsNullOrWhiteSpace(key)) return fallback ?? string.Empty;
        if (_strings.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value)) return value;
        return fallback ?? key;
    }

    public static void Reload()
    {
        _explicitLanguageCode = null;
        LoadLocales();
        ApplyLocalePreset(LocaleCode, applyCurrency: false);

        try
        {
            DataTable table = Database.Query("SELECT Key, Value FROM Settings");
            foreach (DataRow row in table.Rows)
            {
                string key = Convert.ToString(row["Key"]) ?? string.Empty;
                string value = Convert.ToString(row["Value"]) ?? string.Empty;
                Apply(key, value);
            }
        }
        catch
        {
            // Defaults above keep the till usable even before Settings exists.
        }

        ApplyLocalePreset(LocaleCode, applyCurrency: false);
        // Re-apply explicit UI language and currency settings from DB.
        try
        {
            DataTable table = Database.Query("SELECT Key, Value FROM Settings WHERE Key IN ('AppLanguage','Language','CurrencySymbol','CurrencyCode')");
            foreach (DataRow row in table.Rows)
                Apply(Convert.ToString(row["Key"]) ?? string.Empty, Convert.ToString(row["Value"]) ?? string.Empty);
        }
        catch
        {
            // Ignore - defaults/preset already applied.
        }

        SettingsChanged?.Invoke();
    }

    public static void SaveSettings(IEnumerable<KeyValuePair<string, string>> settings)
    {
        foreach (KeyValuePair<string, string> setting in settings)
        {
            Database.Execute(@"INSERT INTO Settings(Key, Value) VALUES(@k, @v)
                               ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value", command =>
            {
                command.Parameters.AddWithValue("@k", setting.Key);
                command.Parameters.AddWithValue("@v", setting.Value ?? string.Empty);
            });
        }

        Reload();
    }

    public static LocaleOption GetLocale(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return AvailableLocales.FirstOrDefault();
        return AvailableLocales.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase))
            ?? AvailableLocales.FirstOrDefault();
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
            case "AppLanguage":
                ApplyLanguage(value);
                break;
            case "Language":
                if (IsSupportedLanguageCode(value))
                    ApplyLanguage(value);
                else if (!string.IsNullOrWhiteSpace(value))
                {
                    LocaleCode = value.Trim();
                    ApplyLocalePreset(LocaleCode, applyCurrency: false);
                }
                break;
            case "Locale":
            case "Culture":
                if (!string.IsNullOrWhiteSpace(value))
                {
                    LocaleCode = value.Trim();
                    ApplyLocalePreset(LocaleCode, applyCurrency: false);
                }
                break;
            case "CurrencySymbol":
                if (!string.IsNullOrWhiteSpace(value)) CurrencySymbol = value.Trim();
                break;
            case "CurrencyCode":
                if (!string.IsNullOrWhiteSpace(value)) CurrencyCode = value.Trim().ToUpperInvariant();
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
                    if (method.Length > 0 && !methods.Contains(method, StringComparer.OrdinalIgnoreCase)) methods.Add(method);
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

    private static void ApplyLocalePreset(string code, bool applyCurrency)
    {
        LocaleOption locale = GetLocale(code);
        if (locale == null) return;
        LocaleCode = locale.Code;
        if (string.IsNullOrWhiteSpace(_explicitLanguageCode))
        {
            LanguageCode = ResolveLanguageCode(locale);
            LoadLanguageStrings(LanguageCode);
        }
        _culture = ResolveFallbackCulture(locale.Culture);
        if (applyCurrency)
        {
            CurrencySymbol = locale.CurrencySymbol;
            CurrencyCode = locale.CurrencyCode;
        }
    }

    private static void ApplyLanguage(string value)
    {
        string code = NormalizeLanguageCode(value);
        if (string.IsNullOrWhiteSpace(code)) return;
        _explicitLanguageCode = code;
        LanguageCode = code;
        LoadLanguageStrings(LanguageCode);
    }

    public static IReadOnlyList<UiLanguageOption> SupportedUiLanguages { get; } = new[]
    {
        new UiLanguageOption("en", "English"),
        new UiLanguageOption("fr", "French"),
        new UiLanguageOption("pt", "Portuguese"),
        new UiLanguageOption("es", "Spanish"),
        new UiLanguageOption("zh", "Chinese")
    };

    public static bool IsSupportedLanguageCode(string value)
    {
        string code = NormalizeLanguageCode(value);
        return !string.IsNullOrWhiteSpace(code);
    }

    private static string NormalizeLanguageCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        string v = value.Trim().ToLowerInvariant();
        return v switch
        {
            "en" or "english" => "en",
            "fr" or "french" or "francais" or "français" => "fr",
            "pt" or "portuguese" or "portugues" or "português" => "pt",
            "es" or "spanish" or "espanol" or "español" => "es",
            "zh" or "chinese" => "zh",
            _ => null
        };
    }

    private static void LoadLocales()
    {
        List<LocaleOption> loaded = new List<LocaleOption>();
        string dir = Path.Combine(AppContext.BaseDirectory, "locales");
        if (Directory.Exists(dir))
        {
            foreach (string file in Directory.EnumerateFiles(dir, "*.json").OrderBy(f => f))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    LocaleOption option = JsonSerializer.Deserialize<LocaleOption>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    if (option == null || string.IsNullOrWhiteSpace(option.Code)) continue;
                    option.Code = option.Code.Trim();
                    option.Name = string.IsNullOrWhiteSpace(option.Name) ? option.Code : option.Name.Trim();
                    option.Culture = string.IsNullOrWhiteSpace(option.Culture) ? option.Code : option.Culture.Trim();
                    option.CurrencySymbol = string.IsNullOrWhiteSpace(option.CurrencySymbol) ? CurrencySymbol : option.CurrencySymbol.Trim();
                    option.CurrencyCode = string.IsNullOrWhiteSpace(option.CurrencyCode) ? CurrencyCode : option.CurrencyCode.Trim().ToUpperInvariant();
                    NormalizeLocale(option);
                    if (!loaded.Any(l => string.Equals(l.Code, option.Code, StringComparison.OrdinalIgnoreCase)))
                        loaded.Add(option);
                }
                catch
                {
                    // Ignore malformed locale file; built-ins/defaults keep the app usable.
                }
            }
        }

        if (loaded.Count == 0)
        {
            loaded.Add(NormalizeLocale(new LocaleOption { Code = "en-US", Language = "English", Country = "United States", Culture = "en-US", CurrencySymbol = "$", CurrencyCode = "USD" }));
            loaded.Add(NormalizeLocale(new LocaleOption { Code = "fr-FR", Language = "French", Country = "France", Culture = "fr-FR", CurrencySymbol = "€", CurrencyCode = "EUR" }));
            loaded.Add(NormalizeLocale(new LocaleOption { Code = "pt-BR", Language = "Portuguese", Country = "Brazil", Culture = "pt-BR", CurrencySymbol = "R$", CurrencyCode = "BRL" }));
            loaded.Add(NormalizeLocale(new LocaleOption { Code = "es-ES", Language = "Spanish", Country = "Spain", Culture = "es-ES", CurrencySymbol = "€", CurrencyCode = "EUR" }));
            loaded.Add(NormalizeLocale(new LocaleOption { Code = "zh-CN", Language = "Chinese", Country = "China", Culture = "zh-CN", CurrencySymbol = "¥", CurrencyCode = "CNY" }));
        }

        _locales = loaded;
    }

    private static LocaleOption NormalizeLocale(LocaleOption option)
    {
        if (option == null) return option;
        if (string.IsNullOrWhiteSpace(option.Language) || string.IsNullOrWhiteSpace(option.Country))
        {
            string name = option.Name ?? string.Empty;
            int open = name.IndexOf('(');
            int close = name.LastIndexOf(')');
            if (open > 0 && close > open)
            {
                if (string.IsNullOrWhiteSpace(option.Language)) option.Language = name.Substring(0, open).Trim();
                if (string.IsNullOrWhiteSpace(option.Country)) option.Country = name.Substring(open + 1, close - open - 1).Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(option.Language)) option.Language = option.Culture;
        if (string.IsNullOrWhiteSpace(option.Country)) option.Country = option.Code;
        if (string.IsNullOrWhiteSpace(option.LanguageCode)) option.LanguageCode = ResolveLanguageCode(option);
        if (string.IsNullOrWhiteSpace(option.Name)) option.Name = option.Language + " (" + option.Country + ")";
        return option;
    }

    private static string ResolveLanguageCode(LocaleOption option)
    {
        if (option == null) return "en";
        if (!string.IsNullOrWhiteSpace(option.LanguageCode)) return option.LanguageCode.Trim().ToLowerInvariant();
        string language = (option.Language ?? string.Empty).Trim().ToLowerInvariant();
        return language switch
        {
            "english" => "en",
            "french" => "fr",
            "portuguese" => "pt",
            "spanish" => "es",
            "chinese" => "zh",
            _ => (option.Culture ?? "en").Split('-', '_')[0].ToLowerInvariant()
        };
    }

    private static void LoadLanguageStrings(string languageCode)
    {
        Dictionary<string, string> strings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string code = string.IsNullOrWhiteSpace(languageCode) ? "en" : languageCode.Trim().ToLowerInvariant();
        string[] candidates =
        {
            Path.Combine(AppContext.BaseDirectory, "locales", "languages", code + ".json"),
            Path.Combine(AppContext.BaseDirectory, "locales", "lang", code + ".json")
        };

        foreach (string path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                string json = File.ReadAllText(path);
                Dictionary<string, string> parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                if (parsed == null) continue;
                foreach (KeyValuePair<string, string> pair in parsed)
                {
                    if (!string.IsNullOrWhiteSpace(pair.Key)) strings[pair.Key.Trim()] = pair.Value ?? string.Empty;
                }
                break;
            }
            catch
            {
                // Keep defaults/fallbacks when a language file is malformed.
            }
        }

        _strings = strings;
    }

    private static CultureInfo ResolveFallbackCulture(string name)
    {
        foreach (string candidate in new[] { name, "en-KE", "en-US" })
        {
            if (string.IsNullOrWhiteSpace(candidate)) continue;
            try { return CultureInfo.GetCultureInfo(candidate); }
            catch (CultureNotFoundException) { }
        }

        return CultureInfo.CurrentCulture;
    }
}

public sealed class LocaleOption
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Culture { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;

    public override string ToString()
    {
        if (!string.IsNullOrWhiteSpace(Language) && !string.IsNullOrWhiteSpace(Country))
            return Language + " (" + Country + ")";
        return string.IsNullOrWhiteSpace(Name) ? Code : Name;
    }
}

public sealed class UiLanguageOption
{
    public UiLanguageOption(string code, string name)
    {
        Code = code;
        Name = name;
    }

    public string Code { get; }
    public string Name { get; }
    public override string ToString() => Name;
}
