using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using NanoWatch.App.Assets;
using NanoWatch.App.Hosting;
using NanoWatch.App.UI;
using NanoWatch.Application.Engine;
using NanoWatch.Application.Rules;
using NanoWatch.Application.Nano;
using NanoWatch.Application.Session;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;
using NanoWatch.Infrastructure.Storage;
using NanoWatch.Overlay;
using MessageBox = System.Windows.MessageBox;
using WpfApplication = System.Windows.Application;

namespace NanoWatch.App.Services;

public sealed class TrayApplicationCoordinator : IDisposable
{
    private readonly IConfigStore _configStore;
    private readonly IRuleStore _ruleStore;
    private readonly RuleBootstrap _ruleBootstrap;
    private readonly IMonitorProvider _monitors;
    private readonly IWatchDiagnostics _diagnostics;
    private readonly WatchAppState _appState;
    private readonly WatchSession _session;
    private readonly OverlayManager _overlay;
    private readonly WatchEngine _engine;
    private readonly MatchNotificationHandler _matchHandler;
    private readonly CaptureRegionDebugMapper _captureRegionMapper;
    private NotifyIcon? _tray;
    private Icon? _trayIcon;
    private DebugWindow? _debugWindow;
    private StopControlWindow? _stopControl;
    private MonitoringStatusWindow? _monitoringStatus;
    private ToolStripMenuItem? _pauseItem;
    private IReadOnlyList<WatchRule>? _rulesOverlayPreview;
    private bool _forceCaptureOverlayForRulesEditor;
    private ToolStripMenuItem? _statusItem;
    private ToolStripMenuItem? _debugItem;
    private DispatcherTimer? _captureOverlayTimer;
    private DispatcherTimer? _captureRegionsPinTimer;
    private DateTimeOffset? _captureRegionsPinUntil;
    private IReadOnlyList<string>? _captureRegionsPinRuleIds;
    private bool _captureOverlayHintLogged;

    public TrayApplicationCoordinator(
        IConfigStore configStore,
        IRuleStore ruleStore,
        RuleBootstrap ruleBootstrap,
        IMonitorProvider monitors,
        IWatchDiagnostics diagnostics,
        WatchAppState appState,
        WatchSession session,
        OverlayManager overlay,
        WatchEngine engine,
        MatchNotificationHandler matchHandler,
        CaptureRegionDebugMapper captureRegionMapper)
    {
        _configStore = configStore;
        _ruleStore = ruleStore;
        _ruleBootstrap = ruleBootstrap;
        _monitors = monitors;
        _diagnostics = diagnostics;
        _appState = appState;
        _session = session;
        _overlay = overlay;
        _engine = engine;
        _matchHandler = matchHandler;
        _captureRegionMapper = captureRegionMapper;
    }

    public void Initialize(WpfApplication application)
    {
        _appState.Config = _configStore.Load();
        _overlay.SetShowLabel(_appState.Config.ShowNanoLabelOnBorder);
        _overlay.SetShowCaptureRegions(_appState.Config.ShowCaptureRegionOverlay);
        SyncDebugSummaries();
        _diagnostics.Log(
            _appState.Config.LocalOnlyMode
                ? "Local-only mode ON — no Nano HTTP."
                : "Nano HTTP enabled — set URL in settings.");
        _engine.MatchDetected += OnMatchDetected;
        _stopControl = new StopControlWindow();
        _stopControl.StopConfirmed += () => StopWatching();
        _monitoringStatus = new MonitoringStatusWindow();
        _monitoringStatus.CaptureRegionsPreviewRequested += PinCaptureRegionsPreview;
        BuildTray();
        SyncDebugPanel();

        if (_appState.Config.ActiveMonitorIds.Count > 0 && !_appState.Config.Paused)
        {
            StartWatching(_appState.Config.ActiveMonitorIds);
        }
        else
        {
            SyncStopControl();
            UpdateTrayStatus();
            if (_appState.Config.ActiveMonitorIds.Count == 0)
            {
                ShowMonitorPicker();
            }
        }

        StartCaptureOverlayRefreshTimer();
        application.Exit += (_, _) => Dispose();
    }

    private void StartCaptureOverlayRefreshTimer()
    {
        _captureOverlayTimer = new DispatcherTimer(DispatcherPriority.Background, WpfApplication.Current.Dispatcher)
        {
            Interval = TimeSpan.FromSeconds(2),
        };
        _captureOverlayTimer.Tick += (_, _) => RefreshCaptureRegionOverlays();
        _captureOverlayTimer.Start();
    }

    private void BuildTray()
    {
        _trayIcon = TrayIconFactory.Create();
        _tray = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Nano Watch",
            Visible = true,
        };

        _statusItem = new ToolStripMenuItem("Idle") { Enabled = false };
        _pauseItem = new ToolStripMenuItem("Pause watching", null, (_, _) => TogglePause());
        _debugItem = new ToolStripMenuItem("Show debug log", null, (_, _) => ToggleDebugPanel())
        {
            Checked = _appState.Config.ShowDebugPanel,
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripMenuItem("Start / change monitors…", null, (_, _) => ShowMonitorPicker()));
        menu.Items.Add(_pauseItem);
        menu.Items.Add(new ToolStripMenuItem("Stop watching", null, (_, _) => StopWatching()));
        menu.Items.Add(_debugItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Nano settings…", null, (_, _) => ShowSettings()));
        menu.Items.Add(new ToolStripMenuItem("Watch rules…", null, (_, _) => OpenRulesSettings()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => ExitApp()));

        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowMonitorPicker();
        UpdateTrayStatus();
    }

    private void ToggleDebugPanel()
    {
        _appState.Config.ShowDebugPanel = !_appState.Config.ShowDebugPanel;
        if (_debugItem is not null)
        {
            _debugItem.Checked = _appState.Config.ShowDebugPanel;
        }

        _configStore.Save(_appState.Config);
        SyncDebugPanel();
    }

    private void SyncDebugPanel()
    {
        if (_appState.Config.ShowDebugPanel)
        {
            _debugWindow ??= new DebugWindow(_diagnostics);
            if (!_debugWindow.IsVisible)
            {
                _debugWindow.Show();
            }
        }
        else if (_debugWindow is not null)
        {
            _debugWindow.Hide();
        }
    }

    private void SyncDebugSummaries()
    {
        _diagnostics.VerboseRuleEvaluations = _appState.Config.VerboseDebugLog;
        _diagnostics.SetNanoSummary(
            _appState.Config.LocalOnlyMode ? "local-only (no HTTP)" : "nano HTTP when configured");
        UpdateSessionDebugSummary();
    }

    private void UpdateSessionDebugSummary()
    {
        if (_appState.Config.Paused)
        {
            _diagnostics.SetSessionSummary("paused");
            return;
        }

        if (_session.MonitorIds.Count == 0)
        {
            _diagnostics.SetSessionSummary("idle — no monitors");
            return;
        }

        _diagnostics.SetSessionSummary($"watching {_session.MonitorIds.Count} monitor(s)");
    }

    private void ShowMonitorPicker()
    {
        var monitors = _monitors.List();
        var picker = new MonitorPickerWindow(monitors, _appState.Config.ActiveMonitorIds);
        var ok = picker.ShowDialog();
        if (ok != true)
        {
            if (_session.MonitorIds.Count == 0)
            {
                _statusItem!.Text = "No monitors selected";
            }

            return;
        }

        _appState.Config.ActiveMonitorIds = picker.SelectedMonitorIds.ToList();
        _appState.Config.Paused = false;
        _configStore.Save(_appState.Config);
        StartWatching(_appState.Config.ActiveMonitorIds);
    }

    private void ShowSettings()
    {
        var dialog = new SettingsWindow(_configStore, _appState.Config);
        if (dialog.ShowDialog() == true)
        {
            _appState.Config = dialog.SavedConfig;
            _overlay.SetShowLabel(_appState.Config.ShowNanoLabelOnBorder);
            _overlay.SetShowCaptureRegions(_appState.Config.ShowCaptureRegionOverlay);
            SyncDebugSummaries();
            SyncDebugPanel();
            if (_debugItem is not null)
            {
                _debugItem.Checked = _appState.Config.ShowDebugPanel;
            }

            if (_session.State == WatchSessionState.Watching && !_appState.Config.Paused)
            {
                _overlay.ShowWatching(
                    _monitors.List().Where(m => _session.MonitorIds.Contains(m.Id)));
                RefreshCaptureRegionOverlays();
            }

            _matchHandler.ReplayIfNetworkingEnabled();
        }
    }

    private void OpenRulesSettings()
    {
        var services = ((App)WpfApplication.Current).Services;
        var dialog = new RulesSettingsWindow(
            services.GetRequiredService<IRuleStore>(),
            _monitors,
            _ruleBootstrap,
            onCapturePreviewChanged: SetRulesOverlayPreview,
            onCapturePreviewEnded: ClearRulesOverlayPreview,
            configStore: _configStore);
        try
        {
            if (dialog.ShowDialog() == true && dialog.Saved)
            {
                ClearRulesOverlayPreview();
                RefreshCaptureRegionOverlays();
            }
        }
        finally
        {
            ClearRulesOverlayPreview();
        }
    }

    private void SetRulesOverlayPreview(IReadOnlyList<WatchRule> rules)
    {
        if (_session.MonitorIds.Count == 0 || _appState.Config.Paused)
        {
            return;
        }

        if (!_forceCaptureOverlayForRulesEditor)
        {
            _forceCaptureOverlayForRulesEditor = true;
            _overlay.SetShowCaptureRegions(true);
        }

        _rulesOverlayPreview = rules;
        RefreshCaptureRegionOverlays();
        RefreshMonitoringSummary();
    }

    private void ClearRulesOverlayPreview()
    {
        _rulesOverlayPreview = null;
        if (!_forceCaptureOverlayForRulesEditor)
        {
            return;
        }

        _forceCaptureOverlayForRulesEditor = false;
        RefreshCaptureRegionOverlays();
        RefreshMonitoringSummary();
    }

    private void StartWatching(IEnumerable<string> monitorIds)
    {
        _session.State = WatchSessionState.Watching;
        _session.MonitorIds.Clear();
        foreach (var id in monitorIds)
        {
            _session.MonitorIds.Add(id);
        }

        var monitors = _monitors.List()
            .Where(m => _session.MonitorIds.Contains(m.Id))
            .ToList();

        if (monitors.Count == 0)
        {
            MessageBox.Show("No valid monitors selected.", "Nano Watch", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _ruleBootstrap.EnsureRulesFileExists();

        if (!_ruleStore.Load().Any())
        {
            var defaultRule = WatchRuleTemplates.Create(
                WatchRuleTemplateId.ScreenRegionChange,
                monitors[0].Id);
            _ruleStore.Save(new[] { defaultRule });
            _diagnostics.Log("Added default screen region (inset) watch rule.");
        }

        _ruleBootstrap.RemoveLegacyWebsitePresets();
        _ruleBootstrap.RemoveOutlookVisualMailRules();
        if (_ruleBootstrap.UpgradeFullScreenRegionRulesToInset() > 0)
        {
            _diagnostics.Log("Updated screen region rules to tighter inset capture area.");
        }

        _overlay.ShowWatching(monitors);
        WpfApplication.Current.Dispatcher.BeginInvoke(
            RefreshCaptureRegionOverlays,
            DispatcherPriority.Loaded);
        _appState.Config.Paused = false;
        _configStore.Save(_appState.Config);
        if (!_engine.IsRunning)
        {
            _engine.Start();
        }

        _matchHandler.ReplayIfNetworkingEnabled();

        var names = string.Join(", ", monitors.Select(m => m.DisplayName));
        _diagnostics.Log($"Watching: {names}");
        SyncStopControl();
        UpdateTrayStatus();
    }

    private void StopWatching()
    {
        _appState.Config.Paused = true;
        _appState.Config.ActiveMonitorIds.Clear();
        _session.MonitorIds.Clear();
        _session.State = WatchSessionState.Idle;
        _overlay.HideAll();
        _overlay.ClearCaptureRegionHints();
        if (_engine.IsRunning)
        {
            _ = _engine.StopAsync();
        }

        _diagnostics.Log("Stopped watching (no displays).");
        _configStore.Save(_appState.Config);
        SyncStopControl();
        UpdateTrayStatus();
    }

    private void TogglePause()
    {
        if (_session.MonitorIds.Count == 0)
        {
            ShowMonitorPicker();
            return;
        }

        _appState.Config.Paused = !_appState.Config.Paused;
        if (_appState.Config.Paused)
        {
            _session.State = WatchSessionState.Paused;
            _overlay.HideAll();
            if (_engine.IsRunning)
            {
                _ = _engine.StopAsync();
            }

            _diagnostics.Log("Session paused.");
        }
        else
        {
            StartWatching(_session.MonitorIds);
            return;
        }

        _configStore.Save(_appState.Config);
        SyncStopControl();
        UpdateTrayStatus();
    }

    private void SyncStopControl()
    {
        if (_stopControl is null)
        {
            return;
        }

        var watching = _session.MonitorIds.Count > 0
            && !_appState.Config.Paused
            && _session.State == WatchSessionState.Watching;

        MonitorInfo? anchor = null;
        if (watching)
        {
            anchor = _monitors.List().FirstOrDefault(m => _session.MonitorIds.Contains(m.Id));
        }

        _stopControl.SetActive(watching, anchor);
        RefreshMonitoringSummary();
    }

    private void RefreshMonitoringSummary()
    {
        if (_monitoringStatus is null)
        {
            return;
        }

        var watching = _session.MonitorIds.Count > 0
            && !_appState.Config.Paused
            && _session.State == WatchSessionState.Watching;

        if (!watching)
        {
            _monitoringStatus.SetActive(false, null, null);
            return;
        }

        var anchor = _monitors.List().FirstOrDefault(m => _session.MonitorIds.Contains(m.Id));
        var watched = _monitors.List().Where(m => _session.MonitorIds.Contains(m.Id)).ToList();
        var rules = _rulesOverlayPreview ?? _ruleStore.Load();
        var labelItems = WatchMonitoringSummary.BuildLabelItems(watched, rules, _monitors);
        _monitoringStatus.SetActive(true, anchor, labelItems);
    }

    private void OnMatchDetected(WatchMatchEvent match) =>
        _matchHandler.HandleMatch(match, _tray);

    private void UpdateTrayStatus()
    {
        if (_statusItem is null || _pauseItem is null || _tray is null)
        {
            return;
        }

        UpdateSessionDebugSummary();

        if (_appState.Config.Paused)
        {
            _statusItem.Text = "Paused";
            _pauseItem.Text = "Resume watching";
            _tray.Text = "Nano Watch — paused";
            SyncStopControl();
            return;
        }

        var count = _session.MonitorIds.Count;
        var local = _appState.Config.LocalOnlyMode ? " · local" : "";
        _statusItem.Text = count == 0 ? "Idle" : $"Watching {count} display(s){local}";
        _pauseItem.Text = "Pause watching";
        _tray.Text = count == 0
            ? "Nano Watch"
            : $"Nano Watch — watching {count} display(s){local}";
    }

    private void RefreshCaptureRegionOverlays()
    {
        if (_session.MonitorIds.Count == 0 || _appState.Config.Paused)
        {
            _overlay.ClearCaptureRegionHints();
            return;
        }

        var monitors = _monitors.List().Where(m => _session.MonitorIds.Contains(m.Id)).ToList();
        var rules = ActiveRulesForCaptureOverlay();
        _overlay.SetShowCaptureRegions(ShouldShowCaptureRegions());
        _overlay.UpdateCaptureRegionHints(
            monitors,
            monitor => _captureRegionMapper.ForMonitor(monitor, rules, monitors));

        if (!_captureOverlayHintLogged && _appState.Config.ShowCaptureRegionOverlay && monitors.Count > 0)
        {
            var total = monitors.Sum(m => _captureRegionMapper.ForMonitor(m, rules, monitors).Count);
            if (total == 0 && rules.Any(r => r.Enabled))
            {
                _diagnostics.Log("Capture overlay: no areas drawn — set each rule's Monitor to the display you're watching.");
            }
            else if (total > 0)
            {
                _diagnostics.Log($"Capture overlay: {total} area(s). Turn off in Nano settings if not needed.");
            }

            _captureOverlayHintLogged = true;
        }

        RefreshMonitoringSummary();
    }

    private bool ShouldShowCaptureRegions() =>
        _forceCaptureOverlayForRulesEditor
        || (_captureRegionsPinUntil is { } until && until > DateTimeOffset.UtcNow)
        || _appState.Config.ShowCaptureRegionOverlay;

    private IReadOnlyList<WatchRule> ActiveRulesForCaptureOverlay()
    {
        var rules = (_rulesOverlayPreview ?? _ruleStore.Load()).ToList();
        if (_captureRegionsPinRuleIds is { Count: > 0 } pinIds)
        {
            return rules.Where(r => pinIds.Contains(r.Id, StringComparer.OrdinalIgnoreCase)).ToList();
        }

        return rules;
    }

    private void PinCaptureRegionsPreview(string ruleId)
    {
        if (_session.MonitorIds.Count == 0 || _appState.Config.Paused
            || string.IsNullOrWhiteSpace(ruleId))
        {
            return;
        }

        _captureRegionsPinRuleIds = new[] { ruleId };
        _captureRegionsPinUntil = DateTimeOffset.UtcNow.AddSeconds(5);
        _captureRegionsPinTimer ??= new DispatcherTimer(DispatcherPriority.Background, WpfApplication.Current.Dispatcher);
        _captureRegionsPinTimer.Stop();
        _captureRegionsPinTimer.Interval = TimeSpan.FromSeconds(5);
        _captureRegionsPinTimer.Tick -= OnCaptureRegionsPinElapsed;
        _captureRegionsPinTimer.Tick += OnCaptureRegionsPinElapsed;
        _captureRegionsPinTimer.Start();
        RefreshCaptureRegionOverlays();
    }

    private void OnCaptureRegionsPinElapsed(object? sender, EventArgs e)
    {
        _captureRegionsPinTimer?.Stop();
        _captureRegionsPinUntil = null;
        _captureRegionsPinRuleIds = null;
        RefreshCaptureRegionOverlays();
    }

    private void ExitApp()
    {
        if (_engine.IsRunning)
        {
            _ = _engine.StopAsync();
        }

        _overlay.HideAll();
        if (_debugWindow is not null)
        {
            _debugWindow.Close();
            _debugWindow = null;
        }

        if (_stopControl is not null)
        {
            _stopControl.Close();
            _stopControl = null;
        }

        if (_monitoringStatus is not null)
        {
            _monitoringStatus.Close();
            _monitoringStatus = null;
        }

        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }

        _trayIcon?.Dispose();
        _trayIcon = null;

        WpfApplication.Current.Shutdown();
    }

    public void Dispose()
    {
        _captureOverlayTimer?.Stop();
        _captureRegionsPinTimer?.Stop();
        if (_monitoringStatus is not null)
        {
            _monitoringStatus.CaptureRegionsPreviewRequested -= PinCaptureRegionsPreview;
        }

        _engine.MatchDetected -= OnMatchDetected;
        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }

        _trayIcon?.Dispose();
        _trayIcon = null;
    }
}