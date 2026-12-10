using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using NanoWatch.App.UI;
using NanoWatch.Core.Capture;
using NanoWatch.Core.Diagnostics;
using NanoWatch.Core.Engine;
using NanoWatch.Core.Models;
using NanoWatch.Core.Monitors;
using NanoWatch.Core.Nano;
using NanoWatch.Core.Ocr;
using NanoWatch.Core.Storage;
using NanoWatch.Overlay;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace NanoWatch.App;

public partial class App : Application
{
    private NotifyIcon? _tray;
    private DebugWindow? _debugWindow;
    private readonly ConfigStore _configStore = new();
    private readonly RuleStore _ruleStore = new();
    private readonly OverlayManager _overlay = new();
    private readonly WatchSession _session = new();
    private readonly WatchEventPublisher _publisher = new();
    private WatchEngine? _engine;
    private DispatcherTimer? _heartbeatTimer;
    private AppConfig _config = new();
    private ToolStripMenuItem? _pauseItem;
    private ToolStripMenuItem? _statusItem;
    private ToolStripMenuItem? _debugItem;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _config = _configStore.Load();
        _overlay.SetShowLabel(_config.ShowNanoLabelOnBorder);
        SyncDebugSummaries();
        WatchDebugTrace.Instance.Log(
            _config.LocalOnlyMode
                ? "Local-only mode ON — no Nano HTTP."
                : "Nano HTTP enabled — set URL in settings.");
        EnsureWatchEngine();
        BuildTray();
        SyncDebugPanel();

        if (_config.ActiveMonitorIds.Count > 0 && !_config.Paused)
        {
            StartWatching(_config.ActiveMonitorIds);
        }
        else
        {
            ShowMonitorPicker();
        }
    }

    private void EnsureWatchEngine()
    {
        if (_engine is not null)
        {
            return;
        }

        _engine = new WatchEngine(new GdiScreenCapture(), new StubOcrService(), _ruleStore);
        _engine.MatchDetected += OnMatchDetected;
    }

    private void BuildTray()
    {
        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Nano Watch",
            Visible = true,
        };

        _statusItem = new ToolStripMenuItem("Idle") { Enabled = false };
        _pauseItem = new ToolStripMenuItem("Pause watching", null, (_, _) => TogglePause());
        _debugItem = new ToolStripMenuItem("Show debug log", null, (_, _) => ToggleDebugPanel())
        {
            Checked = _config.ShowDebugPanel,
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripMenuItem("Start / change monitors…", null, (_, _) => ShowMonitorPicker()));
        menu.Items.Add(_pauseItem);
        menu.Items.Add(_debugItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Nano settings…", null, (_, _) => ShowSettings()));
        menu.Items.Add(new ToolStripMenuItem("Edit rules…", null, (_, _) => OpenRulesFile()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => ExitApp()));

        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowMonitorPicker();
        UpdateTrayStatus();
    }

    private void ToggleDebugPanel()
    {
        _config.ShowDebugPanel = !_config.ShowDebugPanel;
        if (_debugItem is not null)
        {
            _debugItem.Checked = _config.ShowDebugPanel;
        }

        _configStore.Save(_config);
        SyncDebugPanel();
    }

    private void SyncDebugPanel()
    {
        if (_config.ShowDebugPanel)
        {
            _debugWindow ??= new DebugWindow();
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
        WatchDebugTrace.Instance.SetNanoSummary(
            _config.LocalOnlyMode ? "local-only (no HTTP)" : "nano HTTP when configured");
        UpdateSessionDebugSummary();
    }

    private void UpdateSessionDebugSummary()
    {
        if (_config.Paused)
        {
            WatchDebugTrace.Instance.SetSessionSummary("paused");
            return;
        }

        if (_session.MonitorIds.Count == 0)
        {
            WatchDebugTrace.Instance.SetSessionSummary("idle — no monitors");
            return;
        }

        WatchDebugTrace.Instance.SetSessionSummary(
            $"watching {_session.MonitorIds.Count} monitor(s)");
    }

    private void ShowMonitorPicker()
    {
        var monitors = MonitorEnumerator.List();
        var picker = new MonitorPickerWindow(monitors, _config.ActiveMonitorIds);
        var ok = picker.ShowDialog();
        if (ok != true)
        {
            if (_session.MonitorIds.Count == 0)
            {
                _statusItem!.Text = "No monitors selected";
            }

            return;
        }

        _config.ActiveMonitorIds = picker.SelectedMonitorIds.ToList();
        _config.Paused = false;
        _configStore.Save(_config);
        StartWatching(_config.ActiveMonitorIds);
    }

    private void ShowSettings()
    {
        var dialog = new SettingsWindow(_configStore, _config);
        if (dialog.ShowDialog() == true)
        {
            _config = dialog.SavedConfig;
            _overlay.SetShowLabel(_config.ShowNanoLabelOnBorder);
            SyncDebugSummaries();
            SyncDebugPanel();
            if (_debugItem is not null)
            {
                _debugItem.Checked = _config.ShowDebugPanel;
            }

            if (_session.State == WatchSessionState.Watching && !_config.Paused)
            {
                _overlay.ShowWatching(
                    MonitorEnumerator.List().Where(m => _session.MonitorIds.Contains(m.Id)));
            }

            if (!_config.LocalOnlyMode)
            {
                _ = _publisher.ReplayQueuedAsync(_config);
            }
        }
    }

    private void OpenRulesFile()
    {
        AppPaths.EnsureDataRoot();
        if (!File.Exists(AppPaths.RulesPath))
        {
            RuleBootstrap.EnsureStarterRules(_config.ActiveMonitorIds);
        }

        Process.Start(new ProcessStartInfo(AppPaths.RulesPath) { UseShellExecute = true });
    }

    private bool NanoNetworkingEnabled() =>
        !_config.LocalOnlyMode && !string.IsNullOrWhiteSpace(_config.NanoApiBase);

    private void StartWatching(IEnumerable<string> monitorIds)
    {
        _session.State = WatchSessionState.Watching;
        _session.MonitorIds.Clear();
        foreach (var id in monitorIds)
        {
            _session.MonitorIds.Add(id);
        }

        var monitors = MonitorEnumerator.List()
            .Where(m => _session.MonitorIds.Contains(m.Id))
            .ToList();

        if (monitors.Count == 0)
        {
            MessageBox.Show("No valid monitors selected.", "Nano Watch", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (RuleBootstrap.EnsureStarterRules(_session.MonitorIds))
        {
            WatchDebugTrace.Instance.Log("Created starter rules.json (full-screen region change).");
            _tray?.ShowBalloonTip(
                5000,
                "Nano Watch",
                "Starter rule created. Change something on screen to trigger a match.",
                ToolTipIcon.Info);
        }

        _overlay.ShowWatching(monitors);
        _config.Paused = false;
        _configStore.Save(_config);
        EnsureWatchEngine();
        _engine!.Start();
        if (NanoNetworkingEnabled())
        {
            StartHeartbeat();
            _ = _publisher.ReplayQueuedAsync(_config);
        }

        var names = string.Join(", ", monitors.Select(m => m.DisplayName));
        WatchDebugTrace.Instance.Log($"Watching: {names}");
        UpdateTrayStatus();
    }

    private void TogglePause()
    {
        if (_session.MonitorIds.Count == 0)
        {
            ShowMonitorPicker();
            return;
        }

        _config.Paused = !_config.Paused;
        if (_config.Paused)
        {
            _session.State = WatchSessionState.Paused;
            _overlay.HideAll();
            StopHeartbeat();
            if (_engine is not null)
            {
                _ = _engine.StopAsync();
            }

            WatchDebugTrace.Instance.Log("Session paused.");
        }
        else
        {
            StartWatching(_session.MonitorIds);
        }

        _configStore.Save(_config);
        UpdateTrayStatus();
    }

    private void OnMatchDetected(WatchMatchEvent match)
    {
        var rule = _ruleStore.Load().FirstOrDefault(r => r.Id == match.RuleId);
        if (rule is null || !rule.Enabled)
        {
            return;
        }

        if (_config.LocalOnlyMode)
        {
            if (rule.LocalToast && _tray is not null)
            {
                _tray.ShowBalloonTip(4000, "Nano Watch (local)", match.Summary, ToolTipIcon.Info);
            }

            return;
        }

        _ = Task.Run(async () =>
        {
            if (rule.NotifyNano)
            {
                await _publisher.PublishMatchAsync(_config, match, rule).ConfigureAwait(false);
            }

            if (rule.LocalToast && _tray is not null)
            {
                _tray.ShowBalloonTip(4000, "Nano Watch", match.Summary, ToolTipIcon.Info);
            }
        });
    }

    private void StartHeartbeat()
    {
        if (!NanoNetworkingEnabled() || _config.HeartbeatIntervalSeconds <= 0)
        {
            return;
        }

        _heartbeatTimer ??= new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(Math.Max(15, _config.HeartbeatIntervalSeconds)),
        };
        _heartbeatTimer.Tick -= OnHeartbeatTick;
        _heartbeatTimer.Tick += OnHeartbeatTick;
        if (!_heartbeatTimer.IsEnabled)
        {
            _heartbeatTimer.Start();
        }
    }

    private void StopHeartbeat()
    {
        if (_heartbeatTimer is not null)
        {
            _heartbeatTimer.Stop();
        }
    }

    private async void OnHeartbeatTick(object? sender, EventArgs e)
    {
        if (_config.Paused || _session.MonitorIds.Count == 0 || !NanoNetworkingEnabled())
        {
            return;
        }

        using var client = new NanoApiClient();
        var monitors = MonitorEnumerator.List()
            .Select(m => new
            {
                Id = m.Id,
                Name = m.DisplayName,
                Watching = _session.MonitorIds.Contains(m.Id),
            })
            .ToList();

        _ = await client.PostHeartbeatAsync(
            _config,
            new
            {
                DeviceId = _config.DeviceId,
                DeviceName = _config.DeviceName,
                Version = "0.1.0",
                Monitors = monitors,
                At = DateTimeOffset.UtcNow.ToString("O"),
            });
    }

    private void UpdateTrayStatus()
    {
        if (_statusItem is null || _pauseItem is null || _tray is null)
        {
            return;
        }

        UpdateSessionDebugSummary();

        if (_config.Paused)
        {
            _statusItem.Text = "Paused";
            _pauseItem.Text = "Resume watching";
            _tray.Text = "Nano Watch — paused";
            return;
        }

        var count = _session.MonitorIds.Count;
        var local = _config.LocalOnlyMode ? " · local" : "";
        _statusItem.Text = count == 0 ? "Idle" : $"Watching {count} display(s){local}";
        _pauseItem.Text = "Pause watching";
        _tray.Text = count == 0
            ? "Nano Watch"
            : $"Nano Watch — watching {count} display(s){local}";
    }

    private void ExitApp()
    {
        StopHeartbeat();
        if (_engine is not null)
        {
            _ = _engine.StopAsync();
        }

        _overlay.HideAll();
        if (_debugWindow is not null)
        {
            _debugWindow.Close();
            _debugWindow = null;
        }

        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }

        _publisher.Dispose();
        Shutdown();
    }
}