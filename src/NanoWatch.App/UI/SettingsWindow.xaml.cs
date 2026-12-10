using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Storage;

namespace NanoWatch.App.UI;

public partial class SettingsWindow : Window
{
    private readonly IConfigStore _configStore;
    private AppConfig _config;

    public SettingsWindow(IConfigStore configStore, AppConfig config)
    {
        InitializeComponent();
        _configStore = configStore;
        _config = config;
        ApiBaseBox.Text = config.NanoApiBase ?? "";
        if (!string.IsNullOrEmpty(config.NanoApiKey))
        {
            ApiKeyBox.Password = config.NanoApiKey;
        }

        LocalOnlyCheck.IsChecked = config.LocalOnlyMode;
        DebugPanelCheck.IsChecked = config.ShowDebugPanel;
        VerboseDebugCheck.IsChecked = config.VerboseDebugLog;
        MatchToastCheck.IsChecked = config.ShowMatchToasts;
        ThumbnailCheck.IsChecked = config.SendThumbnailOnMatch;
        LabelCheck.IsChecked = config.ShowNanoLabelOnBorder;
        CaptureRegionCheck.IsChecked = config.ShowCaptureRegionOverlay;
        ApiBaseBox.IsEnabled = !config.LocalOnlyMode;
        ApiKeyBox.IsEnabled = !config.LocalOnlyMode;
        SmtpHostBox.Text = string.IsNullOrWhiteSpace(config.MatchEmailSmtpHost) ? "smtp.gmail.com" : config.MatchEmailSmtpHost;
        EmailFromBox.Text = config.MatchEmailFrom ?? "";
        EmailDefaultToBox.Text = config.MatchEmailDefaultTo ?? "";
        if (!string.IsNullOrEmpty(config.MatchEmailPassword))
        {
            EmailPasswordBox.Password = config.MatchEmailPassword;
        }

        LocalOnlyCheck.Checked += (_, _) => SetNanoFieldsEnabled(false);
        LocalOnlyCheck.Unchecked += (_, _) => SetNanoFieldsEnabled(true);
    }

    private void SetNanoFieldsEnabled(bool enabled)
    {
        ApiBaseBox.IsEnabled = enabled;
        ApiKeyBox.IsEnabled = enabled;
    }

    public AppConfig SavedConfig { get; private set; } = new();

    private async void OnTestClick(object sender, RoutedEventArgs e)
    {
        ApplyFieldsToConfig();
        if (_config.LocalOnlyMode)
        {
            System.Windows.MessageBox.Show(
                "Turn off Local-only mode to test Nano Core connectivity.",
                "Nano Watch",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var services = ((App)System.Windows.Application.Current).Services;
        var client = services.GetRequiredService<INanoApiClient>();
        var ok = await client.HealthOkAsync(_config);
        System.Windows.MessageBox.Show(
            ok ? "Nano Core responded OK." : "Could not reach Nano Core. Check URL, key, and network.",
            "Nano Watch",
            MessageBoxButton.OK,
            ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private async void OnTestEmailClick(object sender, RoutedEventArgs e)
    {
        ApplyFieldsToConfig();
        _configStore.Save(_config);
        var to = EmailDefaultToBox.Text.Trim();
        if (string.IsNullOrEmpty(to))
        {
            System.Windows.MessageBox.Show(
                "Enter a default notify address (or use the address on the rule).",
                "Nano Watch",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var services = ((App)System.Windows.Application.Current).Services;
        var notifier = services.GetRequiredService<IMatchEmailNotifier>();
        try
        {
            await notifier.SendTestAsync(_config, to);
            System.Windows.MessageBox.Show(
                "Test email sent. Check your inbox (and spam).",
                "Nano Watch",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                ex.Message,
                "Nano Watch — test email failed",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OnRulesClick(object sender, RoutedEventArgs e)
    {
        var services = ((App)System.Windows.Application.Current).Services;
        var dialog = new RulesSettingsWindow(
            services.GetRequiredService<IRuleStore>(),
            services.GetRequiredService<IMonitorProvider>(),
            services.GetRequiredService<RuleBootstrap>());
        dialog.ShowDialog();
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ApplyFieldsToConfig();
        _configStore.Save(_config);
        SavedConfig = _config;
        DialogResult = true;
        Close();
    }

    private void ApplyFieldsToConfig()
    {
        var baseUrl = ApiBaseBox.Text.Trim();
        _config.NanoApiBase = string.IsNullOrEmpty(baseUrl) ? null : baseUrl.TrimEnd('/');
        var key = ApiKeyBox.Password.Trim();
        _config.NanoApiKey = string.IsNullOrEmpty(key) ? null : key;
        _config.LocalOnlyMode = LocalOnlyCheck.IsChecked != false;
        _config.ShowDebugPanel = DebugPanelCheck.IsChecked != false;
        _config.VerboseDebugLog = VerboseDebugCheck.IsChecked == true;
        _config.ShowMatchToasts = MatchToastCheck.IsChecked == true;
        _config.SendThumbnailOnMatch = ThumbnailCheck.IsChecked == true;
        _config.ShowNanoLabelOnBorder = LabelCheck.IsChecked != false;
        _config.ShowCaptureRegionOverlay = CaptureRegionCheck.IsChecked == true;
        _config.MatchEmailSmtpHost = string.IsNullOrWhiteSpace(SmtpHostBox.Text) ? "smtp.gmail.com" : SmtpHostBox.Text.Trim();
        _config.MatchEmailFrom = string.IsNullOrWhiteSpace(EmailFromBox.Text) ? null : EmailFromBox.Text.Trim();
        _config.MatchEmailDefaultTo = string.IsNullOrWhiteSpace(EmailDefaultToBox.Text) ? null : EmailDefaultToBox.Text.Trim();
        var emailPass = EmailPasswordBox.Password.Trim();
        if (!string.IsNullOrEmpty(emailPass))
        {
            _config.MatchEmailPassword = emailPass;
        }
    }
}