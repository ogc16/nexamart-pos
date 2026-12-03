using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class SettingsForm : Form
{
    private readonly ComboBox _locale = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.UiFont, Width = 320 };
    private readonly TextBox _currencySymbol = new TextBox { Font = Theme.UiFont, Width = 160 };
    private readonly TextBox _currencyCode = new TextBox { Font = Theme.UiFont, Width = 160, CharacterCasing = CharacterCasing.Upper };
    private readonly Label _cultureValue = new Label { Font = Theme.UiFont, ForeColor = Theme.Ink, AutoSize = true };
    private readonly Label _status = new Label { Dock = DockStyle.Fill, Font = Theme.SmallFont, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft };

    public SettingsForm()
    {
        Text = "Settings";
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
            Text = "Settings",
            Font = Theme.Sans(20F, FontStyle.Bold),
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(16, 10)
        };
        Label subtitle = new Label
        {
            Text = "Configure language, currency, and local formatting for this terminal.",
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
        card.Height = 320;

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label section = new Label
        {
            Text = "LOCALE & CURRENCY",
            Font = Theme.SectionFont,
            ForeColor = Theme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };

        _locale.SelectedIndexChanged += (s, e) => ApplyLocalePreset();

        Button save = Theme.ActionButton("Save Settings", "save", true);
        save.AutoSize = false;
        save.Width = 160;
        save.Height = 40;
        save.Margin = new Padding(0, 8, 0, 0);
        save.Click += (s, e) => Save();

        Button reload = Theme.ActionButton("Reload", "refresh", false);
        reload.AutoSize = false;
        reload.Width = 120;
        reload.Height = 40;
        reload.Margin = new Padding(8, 8, 0, 0);
        reload.Click += (s, e) => { LocaleService.Reload(); LoadSettings(); SetStatus("Settings reloaded from database.", false); };

        FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = Padding.Empty };
        actions.Controls.Add(save);
        actions.Controls.Add(reload);

        layout.Controls.Add(section, 0, 0);
        layout.SetColumnSpan(section, 2);
        AddRow(layout, 1, "Language / Locale", _locale, "Select a locale preset loaded from the locales folder.");
        AddRow(layout, 2, "Currency symbol", _currencySymbol, "Displayed before amounts, e.g. KSh, $, £.");
        AddRow(layout, 3, "Currency code", _currencyCode, "ISO-style code, e.g. KES, USD, EUR.");
        AddRow(layout, 4, "Format culture", _cultureValue, "Date/number culture used for formatting.");
        layout.Controls.Add(new Label { Dock = DockStyle.Fill }, 0, 5);
        layout.Controls.Add(actions, 1, 5);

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
        _locale.Items.Clear();
        foreach (LocaleOption option in LocaleService.AvailableLocales)
            _locale.Items.Add(option);

        LocaleOption current = LocaleService.GetLocale(LocaleService.LocaleCode);
        if (current != null)
        {
            for (int i = 0; i < _locale.Items.Count; i++)
            {
                if (_locale.Items[i] is LocaleOption o && string.Equals(o.Code, current.Code, StringComparison.OrdinalIgnoreCase))
                {
                    _locale.SelectedIndex = i;
                    break;
                }
            }
        }
        if (_locale.SelectedIndex < 0 && _locale.Items.Count > 0) _locale.SelectedIndex = 0;

        _currencySymbol.Text = LocaleService.CurrencySymbol;
        _currencyCode.Text = LocaleService.CurrencyCode;
        UpdateCultureLabel();
        SetStatus("Loaded from local settings and locales folder.", false);
    }

    private void ApplyLocalePreset()
    {
        if (_locale.SelectedItem is not LocaleOption option) return;
        _currencySymbol.Text = option.CurrencySymbol;
        _currencyCode.Text = option.CurrencyCode;
        _cultureValue.Text = option.Culture;
    }

    private void UpdateCultureLabel()
    {
        LocaleOption option = _locale.SelectedItem as LocaleOption;
        _cultureValue.Text = option?.Culture ?? LocaleService.LocaleCode;
    }

    private void Save()
    {
        try
        {
            LocaleOption locale = _locale.SelectedItem as LocaleOption;
            string symbol = (_currencySymbol.Text ?? string.Empty).Trim();
            string code = (_currencyCode.Text ?? string.Empty).Trim().ToUpperInvariant();

            if (locale == null) { SetStatus("Select a locale.", true); return; }
            if (string.IsNullOrWhiteSpace(symbol)) { SetStatus("Currency symbol is required.", true); return; }
            if (string.IsNullOrWhiteSpace(code)) { SetStatus("Currency code is required.", true); return; }

            LocaleService.SaveSettings(new[]
            {
                new KeyValuePair<string, string>("Locale", locale.Code),
                new KeyValuePair<string, string>("CurrencySymbol", symbol),
                new KeyValuePair<string, string>("CurrencyCode", code)
            });

            LoadSettings();
            SetStatus("Settings saved. Reopen screens to see updated formatting everywhere.", false);
        }
        catch (Exception ex)
        {
            SetStatus("Could not save settings: " + ex.Message, true);
        }
    }

    private void SetStatus(string message, bool error)
    {
        _status.Text = message;
        _status.ForeColor = error ? Theme.Danger : Theme.Muted;
    }
}
