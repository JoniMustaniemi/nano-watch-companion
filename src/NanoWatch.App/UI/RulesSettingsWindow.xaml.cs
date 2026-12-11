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
using NanoWatch.Infrastructure.Email;
using NanoWatch.Infrastructure.Ntfy;
using NanoWatch.Infrastructure.Storage;

namespace NanoWatch.App.UI;

public partial class RulesSettingsWindow : Window
{
    private const double MinRegionSize = 0.01;

    private readonly IRuleStore _ruleStore;
    private readonly IMonitorProvider _monitors;
    private readonly RuleBootstrap _bootstrap;
    private readonly IConfigStore _configStore;
    private readonly ObservableCollection<WatchRule> _rules = new();
    private readonly Action<IReadOnlyList<WatchRule>>? _capturePreviewChanged;
    private readonly Action? _capturePreviewEnded;
    private bool _loadingEditor;
    private WatchRule? _boundRule;

    public bool Saved { get; private set; }

    public RulesSettingsWindow(
        IRuleStore ruleStore,
        IMonitorProvider monitors,
        RuleBootstrap bootstrap,
        Action<IReadOnlyList<WatchRule>>? onCapturePreviewChanged = null,
        Action? onCapturePreviewEnded = null,
        IConfigStore? configStore = null)
    {
        InitializeComponent();
        WireRegionSliders();
        _ruleStore = ruleStore;
        _monitors = monitors;
        _bootstrap = bootstrap;
        _configStore = configStore ?? new ConfigStore();
        _capturePreviewChanged = onCapturePreviewChanged;
        _capturePreviewEnded = onCapturePreviewEnded;
        Closed += (_, _) => _capturePreviewEnded?.Invoke();

        RulesList.ItemsSource = _rules;
        foreach (var m in _monitors.List())
        {
            MonitorBox.Items.Add(m);
        }

        ConditionBox.ItemsSource = Enum.GetValues<WatchConditionType>();
        foreach (var id in WatchRuleTemplates.AddableTemplateIds)
        {
            TemplateBox.Items.Add(new TemplateItem(id));
        }

        TemplateBox.DisplayMemberPath = nameof(TemplateItem.Label);
        TemplateBox.SelectedIndex = 0;

        RegionPresetBox.Items.Add(new RegionPreset("Inset (inside Nano border)", WatchRuleTemplates.ScreenCaptureInset));
        RegionPresetBox.Items.Add(new RegionPreset("Full screen", NormalizedRect.Full));
        RegionPresetBox.Items.Add(new RegionPreset("Top bar (browser)", new NormalizedRect(0, 0, 1, 0.14)));
        RegionPresetBox.Items.Add(new RegionPreset("Outlook empty unread (center)", WatchRuleTemplates.OutlookEmptyInboxCenter));
        RegionPresetBox.Items.Add(new RegionPreset("Custom…", null));
        RegionPresetBox.DisplayMemberPath = nameof(RegionPreset.Label);

        _bootstrap.RemoveLegacyWebsitePresets();
        _bootstrap.RemoveOutlookVisualMailRules();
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

        MonitorBox.SelectionChanged += (_, _) => NotifyCapturePreviewChanged();
        WindowCaptureTitleBox.TextChanged += (_, _) => NotifyCapturePreviewChanged();
        NameBox.TextChanged += (_, _) => NotifyCapturePreviewChanged();

        if (_rules.Count > 0)
        {
            _boundRule = _rules[0];
        }

        NotifyCapturePreviewChanged();
    }

    private void WireRegionSliders()
    {
        RegionXSlider.ValueChanged += OnRegionSliderChanged;
        RegionYSlider.ValueChanged += OnRegionSliderChanged;
        RegionWSlider.ValueChanged += OnRegionSliderChanged;
        RegionHSlider.ValueChanged += OnRegionSliderChanged;
    }

    private bool RegionSlidersReady =>
        RegionXSlider is not null
        && RegionYSlider is not null
        && RegionWSlider is not null
        && RegionHSlider is not null;

    private void OnRegionSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loadingEditor || !RegionSlidersReady)
        {
            return;
        }

        ClampRegionSliders(sender as System.Windows.Controls.Slider);
        UpdateRegionLabels();

        var custom = RegionPresetBox.Items.Cast<RegionPreset>().Last();
        if (RegionPresetBox.SelectedItem is not RegionPreset selected || !ReferenceEquals(selected, custom))
        {
            _loadingEditor = true;
            RegionPresetBox.SelectedItem = custom;
            _loadingEditor = false;
        }

        NotifyCapturePreviewChanged();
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
        NotifyCapturePreviewChanged();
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
        NotifyCapturePreviewChanged();
    }

    private void OnRuleSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingEditor)
        {
            return;
        }

        if (_boundRule is not null)
        {
            ApplyEditorToRuleSilent(_boundRule);
        }

        _boundRule = RulesList.SelectedItem as WatchRule;
        UpdateEditor(_boundRule);
        NotifyCapturePreviewChanged();
    }

    private void OnEmailNotifyToggled(object sender, RoutedEventArgs e)
    {
        if (_loadingEditor)
        {
            return;
        }

        EmailNotifyToBox.IsEnabled = EmailNotifyCheck.IsChecked == true;
    }

    private void OnNtfyNotifyToggled(object sender, RoutedEventArgs e)
    {
        if (_loadingEditor)
        {
            return;
        }

        NtfyTopicBox.IsEnabled = NtfyNotifyCheck.IsChecked == true;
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
            return;
        }

        if (RulesList.SelectedItem is not WatchRule rule)
        {
            return;
        }

        _loadingEditor = true;
        try
        {
            rule.Region = preset.Rect;
            rule.RegionScreenFallback = preset.Rect;
            LoadRegionFields(preset.Rect);
        }
        finally
        {
            _loadingEditor = false;
        }

        NotifyCapturePreviewChanged();
    }

    private void RefreshConditionPanels()
    {
        var type = ConditionBox.SelectedItem is WatchConditionType ct
            ? ct
            : WatchConditionType.RegionChanged;

        var showText = type is WatchConditionType.TextContains
            or WatchConditionType.ForegroundTitleContains
            or WatchConditionType.OutlookEmptyInboxCleared;
        TextPanel.Visibility = showText ? Visibility.Visible : Visibility.Collapsed;
        CaseSensitiveCheck.Visibility = type is WatchConditionType.TextContains or WatchConditionType.ForegroundTitleContains
            ? Visibility.Visible
            : Visibility.Collapsed;

        SensitivityPanel.Visibility = type == WatchConditionType.RegionChanged
            ? Visibility.Visible
            : Visibility.Collapsed;

        WindowCapturePanel.Visibility = type is WatchConditionType.RegionChanged
            or WatchConditionType.TextContains
            or WatchConditionType.OutlookEmptyInboxCleared
            ? Visibility.Visible
            : Visibility.Collapsed;

        ReportGatePanel.Visibility = type == WatchConditionType.RegionChanged
            ? Visibility.Visible
            : Visibility.Collapsed;

        var needsRegion = type is not WatchConditionType.ForegroundTitleContains;
        RegionPresetBox.IsEnabled = needsRegion;
        RegionCustomGrid.IsEnabled = needsRegion;
        RegionHelpText.IsEnabled = needsRegion;
        RegionCustomGrid.Opacity = needsRegion ? 1 : 0.45;
        if (type == WatchConditionType.ForegroundTitleContains)
        {
            TemplateHint.Text = "Title rules use the focused window on this monitor; capture region is ignored.";
        }
        else if (type == WatchConditionType.OutlookEmptyInboxCleared)
        {
            TemplateHint.Text = WatchRuleTemplates.Describe(WatchRuleTemplateId.OutlookEmptyInbox);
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
            NtfyNotifyCheck.IsChecked = rule.NtfyNotify;
            NtfyTopicBox.Password = rule.NtfyTopic ?? "";
            NtfyTopicBox.IsEnabled = rule.NtfyNotify;
            WindowCaptureTitleBox.Text = rule.CaptureWindowTitleContains ?? "";
            ReportOnlyIfPatternBox.Text = rule.ReportOnlyIfTextPattern ?? "";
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
                return;
            }
        }

        RegionPresetBox.SelectedItem = RegionPresetBox.Items.Cast<RegionPreset>().Last();
    }

    private void LoadRegionFields(NormalizedRect region)
    {
        var restore = _loadingEditor;
        _loadingEditor = true;
        try
        {
            RegionXSlider.Value = region.X;
            RegionYSlider.Value = region.Y;
            RegionWSlider.Value = Math.Max(MinRegionSize, region.Width);
            RegionHSlider.Value = Math.Max(MinRegionSize, region.Height);
            ClampRegionSliders();
            UpdateRegionLabels();
        }
        finally
        {
            _loadingEditor = restore;
        }
    }

    private void UpdateRegionLabels()
    {
        if (!RegionSlidersReady)
        {
            return;
        }

        RegionXLabel.Text = RegionXSlider.Value.ToString("0.###", CultureInfo.InvariantCulture);
        RegionYLabel.Text = RegionYSlider.Value.ToString("0.###", CultureInfo.InvariantCulture);
        RegionWLabel.Text = RegionWSlider.Value.ToString("0.###", CultureInfo.InvariantCulture);
        RegionHLabel.Text = RegionHSlider.Value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private void ClampRegionSliders(System.Windows.Controls.Slider? source = null)
    {
        if (!RegionSlidersReady)
        {
            return;
        }

        var x = RegionXSlider.Value;
        var y = RegionYSlider.Value;
        var w = Math.Max(MinRegionSize, RegionWSlider.Value);
        var h = Math.Max(MinRegionSize, RegionHSlider.Value);

        switch (source?.Name)
        {
            case nameof(RegionXSlider):
                x = Math.Clamp(x, 0, 1 - MinRegionSize);
                w = Math.Min(w, 1 - x);
                break;
            case nameof(RegionWSlider):
                w = Math.Clamp(w, MinRegionSize, 1 - x);
                break;
            case nameof(RegionYSlider):
                y = Math.Clamp(y, 0, 1 - MinRegionSize);
                h = Math.Min(h, 1 - y);
                break;
            case nameof(RegionHSlider):
                h = Math.Clamp(h, MinRegionSize, 1 - y);
                break;
            default:
                w = Math.Clamp(w, MinRegionSize, 1);
                h = Math.Clamp(h, MinRegionSize, 1);
                x = Math.Clamp(x, 0, 1 - w);
                y = Math.Clamp(y, 0, 1 - h);
                w = Math.Min(w, 1 - x);
                h = Math.Min(h, 1 - y);
                break;
        }

        SetSliderValue(RegionXSlider, x);
        SetSliderValue(RegionYSlider, y);
        SetSliderValue(RegionWSlider, w);
        SetSliderValue(RegionHSlider, h);
    }

    private static void SetSliderValue(System.Windows.Controls.Slider slider, double value)
    {
        if (Math.Abs(slider.Value - value) > 0.0000001)
        {
            slider.Value = value;
        }
    }

    private NormalizedRect GetRegionFromSliders()
    {
        if (!RegionSlidersReady)
        {
            return NormalizedRect.ScreenCaptureInset;
        }

        return new NormalizedRect(
            RegionXSlider.Value,
            RegionYSlider.Value,
            RegionWSlider.Value,
            RegionHSlider.Value);
    }

    private void NotifyCapturePreviewChanged()
    {
        if (_loadingEditor || _capturePreviewChanged is null)
        {
            return;
        }

        if (RulesList.SelectedItem is WatchRule rule)
        {
            ApplyEditorToRuleSilent(rule);
        }

        _capturePreviewChanged(_rules);
    }

    private bool ApplyEditorToSelected()
    {
        if (RulesList.SelectedItem is not WatchRule rule)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            System.Windows.MessageBox.Show("Rule name is required.", "Nano Watch", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!int.TryParse(CooldownBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var cooldown)
            || cooldown < 0)
        {
            System.Windows.MessageBox.Show("Cooldown must be a non-negative integer.", "Nano Watch", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        var condition = ConditionBox.SelectedItem is WatchConditionType ct
            ? ct
            : rule.ConditionType;
        if (condition != WatchConditionType.ForegroundTitleContains && !TryParseRegion(out _))
        {
            return false;
        }

        ApplyEditorToRuleSilent(rule);

        if (rule.EmailNotify && MatchEmailConfiguration.TryGetBlockReason(_configStore.Load(), rule, out var emailBlock))
        {
            System.Windows.MessageBox.Show(
                $"Email notify is on for this rule, but mail is not fully set up yet: {emailBlock}",
                "Nano Watch",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        if (rule.NtfyNotify && NtfyMatchConfiguration.TryGetBlockReason(_configStore.Load(), rule, out var ntfyBlock))
        {
            System.Windows.MessageBox.Show(
                $"Ntfy notify is on for this rule, but ntfy is not fully set up yet: {ntfyBlock}",
                "Nano Watch",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        return true;
    }

    private void ApplyEditorToRuleSilent(WatchRule rule)
    {
        rule.Enabled = EnabledCheck.IsChecked == true;
        var name = NameBox.Text.Trim();
        if (!string.IsNullOrEmpty(name))
        {
            rule.Name = name;
        }

        if (MonitorBox.SelectedItem is MonitorInfo monitor)
        {
            rule.MonitorId = monitor.Id;
        }

        if (ConditionBox.SelectedItem is WatchConditionType condition)
        {
            rule.ConditionType = condition;
        }

        if (int.TryParse(CooldownBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var cooldown)
            && cooldown >= 0)
        {
            rule.CooldownSeconds = cooldown;
        }

        rule.LocalToast = LocalToastCheck.IsChecked == true;
        rule.NotifyNano = NotifyNanoCheck.IsChecked == true;
        rule.EmailNotify = EmailNotifyCheck.IsChecked == true;
        var emailTo = EmailNotifyToBox.Text.Trim();
        rule.EmailNotifyTo = string.IsNullOrEmpty(emailTo) ? null : emailTo;
        rule.NtfyNotify = NtfyNotifyCheck.IsChecked == true;
        var ntfyTopic = NtfyTopicBox.Password.Trim();
        rule.NtfyTopic = string.IsNullOrEmpty(ntfyTopic) ? null : ntfyTopic;
        var windowTitle = WindowCaptureTitleBox.Text.Trim();
        rule.CaptureWindowTitleContains = string.IsNullOrEmpty(windowTitle) ? null : windowTitle;
        var gatePattern = ReportOnlyIfPatternBox.Text.Trim();
        rule.ReportOnlyIfTextPattern = string.IsNullOrEmpty(gatePattern) ? null : gatePattern;
        rule.TextPattern = TextPatternBox.Text.Trim();
        rule.CaseSensitive = CaseSensitiveCheck.IsChecked == true;
        rule.ChangeSensitivity = SensitivitySlider.Value;

        if (rule.ConditionType != WatchConditionType.ForegroundTitleContains
            && TryParseRegionSilent(out var rect))
        {
            rule.Region = rect;
            rule.RegionScreenFallback = rect;
        }
    }

    private bool TryParseRegion(out NormalizedRect rect)
    {
        ClampRegionSliders();
        rect = GetRegionFromSliders();
        return true;
    }

    private bool TryParseRegionSilent(out NormalizedRect rect)
    {
        rect = GetRegionFromSliders();
        return rect.Width >= MinRegionSize
            && rect.Height >= MinRegionSize
            && rect.X >= 0
            && rect.Y >= 0
            && rect.X + rect.Width <= 1.001
            && rect.Y + rect.Height <= 1.001;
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

    private static WatchRule Clone(WatchRule r) => r.Clone();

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
                WatchRuleTemplateId.OutlookEmptyInbox => "Outlook - Mail",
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