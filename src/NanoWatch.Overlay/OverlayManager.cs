using NanoWatch.Domain.Monitors;

namespace NanoWatch.Overlay;

public sealed class OverlayManager
{
    private readonly Dictionary<string, BorderOverlayWindow> _windows = new(StringComparer.OrdinalIgnoreCase);
    private bool _showLabel = true;

    public void SetShowLabel(bool showLabel) => _showLabel = showLabel;

    public void SetLabelSuppressed(string monitorId, bool suppressed)
    {
        if (_windows.TryGetValue(monitorId, out var window))
        {
            window.SetLabelSuppressed(suppressed);
        }
    }

    public void ShowWatching(IEnumerable<MonitorInfo> monitors, OverlayVisualState state = OverlayVisualState.Watching, string? setupMonitorId = null)
    {
        var desired = monitors.ToDictionary(m => m.Id, m => m, StringComparer.OrdinalIgnoreCase);

        foreach (var key in _windows.Keys.Where(k => !desired.ContainsKey(k)).ToList())
        {
            _windows[key].Close();
            _windows.Remove(key);
        }

        foreach (var monitor in desired.Values)
        {
            if (!_windows.TryGetValue(monitor.Id, out var window))
            {
                window = new BorderOverlayWindow();
                window.ApplyMonitor(monitor);
                window.Show();
                _windows[monitor.Id] = window;
            }
            else
            {
                window.ApplyMonitor(monitor);
            }

            var visual = setupMonitorId != null && monitor.Id == setupMonitorId
                ? OverlayVisualState.Setup
                : state;
            var clickThrough = visual != OverlayVisualState.Setup;
            window.SetVisualState(visual, _showLabel);
            window.SetClickThrough(clickThrough);
            window.StartAnimation();
        }
    }

    public void HideAll()
    {
        foreach (var window in _windows.Values)
        {
            window.StopAnimation();
            window.Close();
        }

        _windows.Clear();
    }
}
