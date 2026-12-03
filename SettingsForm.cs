using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class SettingsForm : Form
{
    private readonly ComboBox _language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 240 };
    private readonly ComboBox _country = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 240, DisplayMember = "Country" };
    private readonly TextBox _currencySymbol = new TextBox { Font = Theme.UiFont, Width = 160 };
    private readonly TextBox _currencyCode = new TextBox { Font = Theme.UiFont, Width = 160, CharacterCasing = CharacterCasing.Upper };
    private readonly Label _cultureValue = new Label { Font = Theme.UiFont, ForeColor = Theme.Ink, AutoSize = true };
    private readonly Label _status = new Label { Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };
    private bool _loading;

    public SettingsForm()
    {
        Text = LocaleService.T("settings.title", "Settings");
        BackColor = Theme.Background;
        Dock = DockStyle.Fill;
        Padding = new Padding(0);

        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildBody(), 0, 1);
        root.Controls.Add(BuildFooter(), 0, 2);
        Controls.Add(root);

        Load += (s, e) => LoadSettings();
    }

    private Control BuildHeader()
    {
        Panel header = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(16, 12, 16, 0) };
        Label title = new Label
        {
            Text = LocaleService.T("settings.title", "Settings"),
            Font = Theme.Sans(20F, FontStyle.Bold),
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(16, 10)
        };
        Label subtitle = new Label
        {
            Text = LocaleService.T("settings.subtitle", "Configure language, country, currency, and local formatting for this terminal."),
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(18, 44)
        };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        return header;
    }

    private Control BuildBody()
    {
        Panel body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(16, 8, 16, 16), AutoScroll = true };

        Panel card = Theme.CardPanel();
        card.Padding = new Padding(20);
        card.Dock = DockStyle.Top;
        card.Height = 360;

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 8,
            Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label section = new Label
        {
            Text = LocaleService.T("settings.section.locale_currency", "LOCALE & CURRENCY"),
            Font = Theme.SectionFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };

        _language.SelectedIndexChanged += (s, e) => { if (!_loading) LoadCountriesForSelectedLanguage(); };
        _country.SelectedIndexChanged += (s, e) => { if (!_loading) ApplySelectedLocale(); };

        Button save = Theme.ActionButton(LocaleService.T("settings.save", "Save Settings"), "save", true);
        save.AutoSize = false;
        save.Width = 160;
        save.Height = 40;
        save.Margin = new Padding(0, 8, 0, 0);
        save.Click += (s, e) => Save();

        Button reload = Theme.ActionButton(LocaleService.T("settings.reload", "Reload"), "refresh", false);
        reload.AutoSize = false;
        reload.Width = 120;
        reload.Height = 40;
        reload.Margin = new Padding(8, 8, 0, 0);
        reload.Click += (s, e) => { LocaleService.Reload(); LoadSettings(); SetStatus(LocaleService.T("settings.reloaded", "Settings reloaded from database."), false); };

        FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = Padding.Empty };
        actions.Controls.Add(save);
        actions.Controls.Add(reload);

        layout.Controls.Add(section, 0, 0);
        layout.SetColumnSpan(section, 2);
        AddRow(layout, 1, LocaleService.T("settings.language", "Language"), _language, LocaleService.T("settings.language_hint", "Available: English, French, Portuguese, Spanish, Chinese."));
        AddRow(layout, 2, LocaleService.T("settings.country", "Country"), _country, LocaleService.T("settings.country_hint", "Pick the country/region for the selected language."));
        AddRow(layout, 3, LocaleService.T("settings.currency_symbol", "Currency symbol"), _currencySymbol, LocaleService.T("settings.currency_symbol_hint", "Displayed before amounts, e.g. $, €, £, KSh."));
        AddRow(layout, 4, LocaleService.T("settings.currency_code", "Currency code"), _currencyCode, LocaleService.T("settings.currency_code_hint", "ISO-style code, e.g. USD, EUR, KES."));
        AddRow(layout, 5, LocaleService.T("settings.format_culture", "Format culture"), _cultureValue, LocaleService.T("settings.format_culture_hint", "Date/number culture used for formatting."));
        layout.Controls.Add(new Label { Dock = DockStyle.Fill }, 0, 6);
        layout.Controls.Add(actions, 1, 6);

        card.Controls.Add(layout);
        body.Controls.Add(card);
        return body;
    }

    private void AddRow(TableLayoutPanel layout, int row, string label, Control input, string hint)
    {
        Label lbl = new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Theme.UiFont,
            ForeColor = Theme.Ink,
            Margin = Padding.Empty
        };

        FlowLayoutPanel host = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = new Padding(0, 6, 0, 0)
        };
        input.Margin = new Padding(0, 0, 12, 0);
        Label hintLbl = new Label
        {
            Text = hint,
            AutoSize = true,
            Font = Theme.SmallFont,
            ForeColor = Theme.Muted,
            Margin = new Padding(0, 8, 0, 0)
        };
        host.Controls.Add(input);
        host.Controls.Add(hintLbl);

        layout.Controls.Add(lbl, 0, row);
        layout.Controls.Add(host, 1, row);
    }

    private Control BuildFooter()
    {
        Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PaperAlt, Padding = new Padding(16, 0, 16, 0) };
        footer.Controls.Add(_status);
        return footer;
    }

    private void LoadSettings()
    {
        _loading = true;
        try
        {
            string[] languages = LocaleService.AvailableLocales
                .Select(l => l.Language)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(l => LanguageOrder(l)).ThenBy(l => l)
                .ToArray();

            _language.Items.Clear();
            foreach (string language in languages) _language.Items.Add(language);

            LocaleOption current = LocaleService.GetLocale(LocaleService.LocaleCode) ?? LocaleService.AvailableLocales.FirstOrDefault();
            SelectLanguage(current?.Language);
            LoadCountriesForSelectedLanguage(current?.Country);

            if (_language.SelectedIndex < 0 && _language.Items.Count > 0) _language.SelectedIndex = 0;
            if (_country.SelectedIndex < 0 && _country.Items.Count > 0) _country.SelectedIndex = 0;
        }
        finally
        {
            _loading = false;
        }

        ApplySelectedLocale(preserveCurrency: true);
        _currencySymbol.Text = LocaleService.CurrencySymbol;
        _currencyCode.Text = LocaleService.CurrencyCode;
        SetStatus(LocaleService.T("settings.loaded", "Loaded from local settings and locales folder."), false);
    }

    private void SelectLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language)) return;
        for (int i = 0; i < _language.Items.Count; i++)
        {
            if (string.Equals(_language.Items[i]?.ToString(), language, StringComparison.OrdinalIgnoreCase))
            {
                _language.SelectedIndex = i;
                return;
            }
        }
    }

    private void LoadCountriesForSelectedLanguage(string preferredCountry = null)
    {
        string language = _language.SelectedItem?.ToString() ?? string.Empty;
        LocaleOption[] countries = LocaleService.AvailableLocales
            .Where(l => string.Equals(l.Language, language, StringComparison.OrdinalIgnoreCase))
            .OrderBy(l => l.Country)
            .ToArray();

        _loading = true;
        try
        {
            _country.Items.Clear();
            foreach (LocaleOption locale in countries) _country.Items.Add(locale);

            int selected = -1;
            if (!string.IsNullOrWhiteSpace(preferredCountry))
            {
                for (int i = 0; i < _country.Items.Count; i++)
                {
                    if (_country.Items[i] is LocaleOption o && string.Equals(o.Country, preferredCountry, StringComparison.OrdinalIgnoreCase))
                    {
                        selected = i;
                        break;
                    }
                }
            }

            if (selected < 0 && _country.Items.Count > 0) selected = 0;
            _country.SelectedIndex = selected;
        }
        finally
        {
            _loading = false;
        }

        ApplySelectedLocale();
    }

    private void ApplySelectedLocale(bool preserveCurrency = false)
    {
        if (_country.SelectedItem is not LocaleOption option) return;
        _cultureValue.Text = option.Culture;
        if (!preserveCurrency)
        {
            _currencySymbol.Text = option.CurrencySymbol;
            _currencyCode.Text = option.CurrencyCode;
        }
    }

    private void Save()
    {
        try
        {
            LocaleOption locale = _country.SelectedItem as LocaleOption;
            string symbol = (_currencySymbol.Text ?? string.Empty).Trim();
            string code = (_currencyCode.Text ?? string.Empty).Trim().ToUpperInvariant();

            if (locale == null) { SetStatus(LocaleService.T("settings.err.select_locale", "Select a language and country."), true); return; }
            if (string.IsNullOrWhiteSpace(symbol)) { SetStatus(LocaleService.T("settings.err.currency_symbol", "Currency symbol is required."), true); return; }
            if (string.IsNullOrWhiteSpace(code)) { SetStatus(LocaleService.T("settings.err.currency_code", "Currency code is required."), true); return; }

            LocaleService.SaveSettings(new[]
            {
                new KeyValuePair<string, string>("Locale", locale.Code),
                new KeyValuePair<string, string>("CurrencySymbol", symbol),
                new KeyValuePair<string, string>("CurrencyCode", code)
            });

            LoadSettings();
            SetStatus(LocaleService.T("settings.saved", "Settings saved and applied."), false);
        }
        catch (Exception ex)
        {
            SetStatus(LocaleService.T("settings.save_error", "Could not save settings: ") + ex.Message, true);
        }
    }

    private static int LanguageOrder(string language)
    {
        return language?.Trim().ToLowerInvariant() switch
        {
            "english" => 0,
            "french" => 1,
            "portuguese" => 2,
            "spanish" => 3,
            "chinese" => 4,
            _ => 10
        };
    }

    private void SetStatus(string message, bool error)
    {
        _status.Text = message;
        _status.ForeColor = error ? Theme.Danger : Theme.Muted;
    }
}
