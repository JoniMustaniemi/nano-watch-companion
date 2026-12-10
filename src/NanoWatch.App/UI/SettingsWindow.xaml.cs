using System.Windows;
using NanoWatch.Core.Nano;
using NanoWatch.Core.Storage;

namespace NanoWatch.App.UI;

public partial class SettingsWindow : Window
{
    private readonly ConfigStore _configStore;
    private AppConfig _config;

    public SettingsWindow(ConfigStore configStore, AppConfig config)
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
        ThumbnailCheck.IsChecked = config.SendThumbnailOnMatch;
        LabelCheck.IsChecked = config.ShowNanoLabelOnBorder;
        ApiBaseBox.IsEnabled = !config.LocalOnlyMode;
        ApiKeyBox.IsEnabled = !config.LocalOnlyMode;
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
        using var client = new NanoApiClient();
        var ok = await client.HealthOkAsync(_config);
        System.Windows.MessageBox.Show(
            ok ? "Nano Core responded OK." : "Could not reach Nano Core. Check URL, key, and network.",
            "Nano Watch",
            MessageBoxButton.OK,
            ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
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
        _config.SendThumbnailOnMatch = ThumbnailCheck.IsChecked == true;
        _config.ShowNanoLabelOnBorder = LabelCheck.IsChecked != false;
    }
}