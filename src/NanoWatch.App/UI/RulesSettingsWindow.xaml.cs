using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using NanoWatch.Application.Rules;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;
using NanoWatch.Infrastructure.Storage;

namespace NanoWatch.App.UI;

public partial class RulesSettingsWindow : Window
{
    private readonly IRuleStore _ruleStore;
    private readonly IMonitorProvider _monitors;
    private readonly RuleBootstrap _bootstrap;
    private readonly ObservableCollection<WatchRule> _rules = new();
    private bool _loadingEditor;

    public bool Saved { get; private set; }

    public RulesSettingsWindow(IRuleStore ruleStore, IMonitorProvider monitors, RuleBootstrap bootstrap)
    {
        InitializeComponent();
        _ruleStore = ruleStore;
        _monitors = monitors;
        _bootstrap = bootstrap;

        RulesList.ItemsSource = _rules;
        foreach (var m in _monitors.List())
        {
            MonitorBox.Items.Add(m);
        }

        ConditionBox.ItemsSource = Enum.GetValues<WatchConditionType>();
        foreach (var id in Enum.GetValues<WatchRuleTemplateId>())
        {
            TemplateBox.Items.Add(new TemplateItem(id));
        }

        TemplateBox.DisplayMemberPath = nameof(TemplateItem.Label);
        TemplateBox.SelectedIndex = 0;

        RegionPresetBox.Items.Add(new RegionPreset("Full screen", NormalizedRect.Full));
        RegionPresetBox.Items.Add(new RegionPreset("Top bar (browser)", new NormalizedRect(0, 0, 1, 0.14)));
        RegionPresetBox.Items.Add(new RegionPreset("Outlook mail list", WatchRuleTemplates.OutlookMailList));
        RegionPresetBox.Items.Add(new RegionPreset("Outlook Saapuneet badge", WatchRuleTemplates.OutlookSaapuneetBadge));
        RegionPresetBox.Items.Add(new RegionPreset("Custom…", null));
        RegionPresetBox.DisplayMemberPath = nameof(RegionPreset.Label);

        _bootstrap.RemoveLegacyWebsitePresets();
        _bootstrap.UpgradeOutlookVisualRules();
        _bootstrap.EnsureRulesFileExists();
        foreach (var rule in _ruleStore.Load())
        {
            _rules.Add(Clone(rule));
        }

        if (_rules.Count > 0)
        {
            RulesList.SelectedIndex = 0;
        }
        else
        {
            UpdateEditor(null);
        }

        SensitivitySlider.ValueChanged += (_, _) =>
        {
            SensitivityLabel.Text = SensitivitySlider.Value.ToString("0", CultureInfo.InvariantCulture);
        };
    }

    private void OnAddFromTemplateClick(object sender, RoutedEventArgs e)
    {
        if (TemplateBox.SelectedItem is not TemplateItem item)
        {
            return;
        }

        var monitorId = MonitorBox.SelectedItem is MonitorInfo mi
            ? mi.Id
            : _monitors.List().FirstOrDefault()?.Id ?? "";

        var rule = WatchRuleTemplates.Create(item.Id, monitorId);
        TemplateHint.Text = WatchRuleTemplates.Describe(item.Id);
        _rules.Add(rule);
        RulesList.SelectedItem = rule;
    }

    private void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (RulesList.SelectedItem is not WatchRule rule)
        {
            return;
        }

        if (System.Windows.MessageBox.Show($"Delete rule \"{rule.Name}\"?", "Nano Watch", MessageBoxButton.YesNo, MessageBoxImage.Question)
            != MessageBoxResult.Yes)
        {
            return;
        }

        _rules.Remove(rule);
        RulesList.SelectedIndex = _rules.Count > 0 ? 0 : -1;
    }

    private void OnRuleSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingEditor)
        {
            return;
        }

        UpdateEditor(RulesList.SelectedItem as WatchRule);
    }

    private void OnEmailNotifyToggled(object sender, RoutedEventArgs e)
    {
        if (_loadingEditor)
        {
            return;
        }

        EmailNotifyToBox.IsEnabled = EmailNotifyCheck.IsChecked == true;
    }

    private void OnConditionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingEditor)
        {
            return;
        }

        RefreshConditionPanels();
    }

    private void OnRegionPresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingEditor || RegionPresetBox.SelectedItem is not RegionPreset preset)
        {
            return;
        }

        if (preset.Rect is null)
        {
            RegionCustomGrid.Visibility = Visibility.Visible;
            return;
        }

        RegionCustomGrid.Visibility = Visibility.Collapsed;
        if (RulesList.SelectedItem is WatchRule rule)
        {
            rule.Region = preset.Rect;
            LoadRegionFields(rule.Region);
        }
    }

    private void RefreshConditionPanels()
    {
        var type = ConditionBox.SelectedItem is WatchConditionType ct
            ? ct
            : WatchConditionType.RegionChanged;

        TextPanel.Visibility = type is WatchConditionType.TextContains or WatchConditionType.ForegroundTitleContains
            ? Visibility.Visible
            : Visibility.Collapsed;

        SensitivityPanel.Visibility = type is WatchConditionType.RegionChanged or WatchConditionType.OutlookVisualNewMail
            ? Visibility.Visible
            : Visibility.Collapsed;

        WindowCapturePanel.Visibility = type is WatchConditionType.RegionChanged
            or WatchConditionType.TextContains
            or WatchConditionType.OutlookVisualNewMail
            ? Visibility.Visible
            : Visibility.Collapsed;

        ReportGatePanel.Visibility = type == WatchConditionType.RegionChanged
            ? Visibility.Visible
            : Visibility.Collapsed;

        DigitsPanel.Visibility = type == WatchConditionType.OutlookVisualNewMail
            ? Visibility.Visible
            : Visibility.Collapsed;

        var needsRegion = type is not WatchConditionType.ForegroundTitleContains;
        RegionPresetBox.IsEnabled = needsRegion;
        if (type == WatchConditionType.ForegroundTitleContains)
        {
            TemplateHint.Text = "Title rules use the focused window on this monitor; capture region is ignored.";
        }
        else if (type == WatchConditionType.OutlookVisualNewMail)
        {
            TemplateHint.Text = WatchRuleTemplates.Describe(WatchRuleTemplateId.OutlookNewMail);
        }
    }

    private void UpdateEditor(WatchRule? rule)
    {
        _loadingEditor = true;
        try
        {
            if (rule is null)
            {
                EnabledCheck.IsEnabled = false;
                return;
            }

            EnabledCheck.IsEnabled = true;
            EnabledCheck.IsChecked = rule.Enabled;
            NameBox.Text = rule.Name;
            CooldownBox.Text = rule.CooldownSeconds.ToString(CultureInfo.InvariantCulture);
            LocalToastCheck.IsChecked = rule.LocalToast;
            NotifyNanoCheck.IsChecked = rule.NotifyNano;
            EmailNotifyCheck.IsChecked = rule.EmailNotify;
            EmailNotifyToBox.Text = rule.EmailNotifyTo ?? "";
            EmailNotifyToBox.IsEnabled = rule.EmailNotify;
            WindowCaptureTitleBox.Text = rule.CaptureWindowTitleContains ?? "";
            ReportOnlyIfPatternBox.Text = rule.ReportOnlyIfTextPattern ?? "";
            LoadDigitsFields(rule.DigitsRegion);
            TextPatternBox.Text = rule.TextPattern;
            CaseSensitiveCheck.IsChecked = rule.CaseSensitive;
            SensitivitySlider.Value = Math.Clamp(rule.ChangeSensitivity, 4, 40);
            SensitivityLabel.Text = rule.ChangeSensitivity.ToString("0", CultureInfo.InvariantCulture);
            ConditionBox.SelectedItem = rule.ConditionType;

            MonitorBox.SelectedItem = MonitorBox.Items.Cast<MonitorInfo>()
                .FirstOrDefault(m => m.Id == rule.MonitorId)
                ?? MonitorBox.Items.Cast<MonitorInfo>().FirstOrDefault();

            SelectRegionPreset(rule.Region);
            LoadRegionFields(rule.Region);
            RefreshConditionPanels();
        }
        finally
        {
            _loadingEditor = false;
        }
    }

    private void SelectRegionPreset(NormalizedRect region)
    {
        foreach (RegionPreset preset in RegionPresetBox.Items)
        {
            if (preset.Rect is not null && RegionsEqual(preset.Rect, region))
            {
                RegionPresetBox.SelectedItem = preset;
                RegionCustomGrid.Visibility = Visibility.Collapsed;
                return;
            }
        }

        RegionPresetBox.SelectedItem = RegionPresetBox.Items.Cast<RegionPreset>().Last();
        RegionCustomGrid.Visibility = Visibility.Visible;
    }

    private void LoadRegionFields(NormalizedRect region)
    {
        RegionXBox.Text = region.X.ToString("0.###", CultureInfo.InvariantCulture);
        RegionYBox.Text = region.Y.ToString("0.###", CultureInfo.InvariantCulture);
        RegionWBox.Text = region.Width.ToString("0.###", CultureInfo.InvariantCulture);
        RegionHBox.Text = region.Height.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private bool ApplyEditorToSelected()
    {
        if (RulesList.SelectedItem is not WatchRule rule)
        {
            return true;
        }

        rule.Enabled = EnabledCheck.IsChecked == true;
        rule.Name = NameBox.Text.Trim();
        if (string.IsNullOrEmpty(rule.Name))
        {
            System.Windows.MessageBox.Show("Rule name is required.", "Nano Watch", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (MonitorBox.SelectedItem is MonitorInfo monitor)
        {
            rule.MonitorId = monitor.Id;
        }

        if (ConditionBox.SelectedItem is WatchConditionType condition)
        {
            rule.ConditionType = condition;
        }

        if (!int.TryParse(CooldownBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var cooldown)
            || cooldown < 0)
        {
            System.Windows.MessageBox.Show("Cooldown must be a non-negative integer.", "Nano Watch", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        rule.CooldownSeconds = cooldown;
        rule.LocalToast = LocalToastCheck.IsChecked == true;
        rule.NotifyNano = NotifyNanoCheck.IsChecked == true;
        rule.EmailNotify = EmailNotifyCheck.IsChecked == true;
        var emailTo = EmailNotifyToBox.Text.Trim();
        rule.EmailNotifyTo = string.IsNullOrEmpty(emailTo) ? null : emailTo;
        var windowTitle = WindowCaptureTitleBox.Text.Trim();
        rule.CaptureWindowTitleContains = string.IsNullOrEmpty(windowTitle) ? null : windowTitle;
        var gatePattern = ReportOnlyIfPatternBox.Text.Trim();
        rule.ReportOnlyIfTextPattern = string.IsNullOrEmpty(gatePattern) ? null : gatePattern;
        if (!TryParseDigitsRegion(out var digits))
        {
            return false;
        }

        rule.DigitsRegion = digits;
        rule.DigitsRegionScreenFallback = digits;
        rule.TextPattern = TextPatternBox.Text.Trim();
        rule.CaseSensitive = CaseSensitiveCheck.IsChecked == true;
        rule.ChangeSensitivity = SensitivitySlider.Value;

        if (RegionPresetBox.SelectedItem is RegionPreset { Rect: null }
            || RegionCustomGrid.Visibility == Visibility.Visible)
        {
            if (!TryParseRegion(out var rect))
            {
                return false;
            }

            rule.Region = rect;
        }
        else if (RegionPresetBox.SelectedItem is RegionPreset { Rect: not null } preset)
        {
            rule.Region = preset.Rect;
        }

        return true;
    }

    private bool TryParseRegion(out NormalizedRect rect)
    {
        rect = NormalizedRect.Full;
        if (!double.TryParse(RegionXBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
            || !double.TryParse(RegionYBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var y)
            || !double.TryParse(RegionWBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var w)
            || !double.TryParse(RegionHBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var h))
        {
            System.Windows.MessageBox.Show("Region values must be numbers between 0 and 1.", "Nano Watch", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (w <= 0 || h <= 0)
        {
            System.Windows.MessageBox.Show("Region width and height must be greater than 0.", "Nano Watch", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        rect = new NormalizedRect(x, y, w, h);
        return true;
    }

    private void LoadDigitsFields(NormalizedRect region)
    {
        DigitsXBox.Text = region.X.ToString("0.###", CultureInfo.InvariantCulture);
        DigitsYBox.Text = region.Y.ToString("0.###", CultureInfo.InvariantCulture);
        DigitsWBox.Text = region.Width.ToString("0.###", CultureInfo.InvariantCulture);
        DigitsHBox.Text = region.Height.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private bool TryParseDigitsRegion(out NormalizedRect rect)
    {
        rect = new NormalizedRect(0, 0, 0, 0);
        var wx = DigitsWBox.Text.Trim();
        var hx = DigitsHBox.Text.Trim();
        if (string.IsNullOrEmpty(wx) || string.IsNullOrEmpty(hx)
            || (double.TryParse(wx, NumberStyles.Float, CultureInfo.InvariantCulture, out var w0) && w0 <= 0)
            || (double.TryParse(hx, NumberStyles.Float, CultureInfo.InvariantCulture, out var h0) && h0 <= 0))
        {
            return true;
        }

        if (!double.TryParse(DigitsXBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
            || !double.TryParse(DigitsYBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var y)
            || !double.TryParse(wx, NumberStyles.Float, CultureInfo.InvariantCulture, out var w)
            || !double.TryParse(hx, NumberStyles.Float, CultureInfo.InvariantCulture, out var h))
        {
            System.Windows.MessageBox.Show(
                "Unread badge region values must be numbers between 0 and 1.",
                "Nano Watch",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }

        rect = new NormalizedRect(x, y, w, h);
        return true;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!ApplyEditorToSelected())
        {
            return;
        }

        _ruleStore.Save(_rules.Select(Clone));
        Saved = true;
        DialogResult = true;
        Close();
    }

    private void OnEditJsonClick(object sender, RoutedEventArgs e)
    {
        if (!ApplyEditorToSelected())
        {
            return;
        }

        _ruleStore.Save(_rules.Select(Clone));
        AppPaths.EnsureDataRoot();
        Process.Start(new ProcessStartInfo(AppPaths.RulesPath) { UseShellExecute = true });
    }

    private static WatchRule Clone(WatchRule r) => new()
    {
        Id = r.Id,
        Name = r.Name,
        Enabled = r.Enabled,
        MonitorId = r.MonitorId,
        Region = r.Region,
        ConditionType = r.ConditionType,
        TextPattern = r.TextPattern,
        CaseSensitive = r.CaseSensitive,
        ChangeSensitivity = r.ChangeSensitivity,
        CooldownSeconds = r.CooldownSeconds,
        NotifyNano = r.NotifyNano,
        LocalToast = r.LocalToast,
        EmailNotify = r.EmailNotify,
        EmailNotifyTo = r.EmailNotifyTo,
        CaptureWindowTitleContains = r.CaptureWindowTitleContains,
        ReportOnlyIfTextPattern = r.ReportOnlyIfTextPattern,
        ReportOnlyIfRegion = r.ReportOnlyIfRegion,
        ReportOnlyIfScreenRegion = r.ReportOnlyIfScreenRegion,
        RegionScreenFallback = r.RegionScreenFallback,
        DigitsRegion = r.DigitsRegion,
        DigitsRegionScreenFallback = r.DigitsRegionScreenFallback,
    };

    private static bool RegionsEqual(NormalizedRect a, NormalizedRect b) =>
        Math.Abs(a.X - b.X) < 0.001
        && Math.Abs(a.Y - b.Y) < 0.001
        && Math.Abs(a.Width - b.Width) < 0.001
        && Math.Abs(a.Height - b.Height) < 0.001;

    private sealed record RegionPreset(string Label, NormalizedRect? Rect);

    private sealed class TemplateItem
    {
        public TemplateItem(WatchRuleTemplateId id)
        {
            Id = id;
            Label = id switch
            {
                WatchRuleTemplateId.OutlookNewMail => "Outlook — new mail",
                WatchRuleTemplateId.WebsiteTextInBar => "Website text in bar",
                WatchRuleTemplateId.ForegroundTitle => "Window title",
                WatchRuleTemplateId.ScreenRegionChange => "Screen region change",
                _ => id.ToString(),
            };
        }

        public WatchRuleTemplateId Id { get; }
        public string Label { get; }
    }
}