using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Overlay;

public sealed class OverlayManager
{
    private readonly Dictionary<string, BorderOverlayWindow> _borderWindows = new(StringComparer.OrdinalIgnoreCase);
    private bool _showLabel = true;
    private bool _showCaptureRegions = true;

    public void SetShowLabel(bool showLabel) => _showLabel = showLabel;

    public void SetShowCaptureRegions(bool show) => _showCaptureRegions = show;

    public void SetLabelSuppressed(string monitorId, bool suppressed)
    {
        if (_borderWindows.TryGetValue(monitorId, out var window))
        {
            window.SetLabelSuppressed(suppressed);
        }
    }

    public bool HasCapturePreviewOnMonitor(string monitorId) =>
        _borderWindows.TryGetValue(monitorId, out var window) && window.HasCapturePreview;

    public void SetCaptureSuppressed(string monitorId, bool suppressed)
    {
        if (_borderWindows.TryGetValue(monitorId, out var window))
        {
            window.SetCaptureSuppressed(suppressed);
        }
    }

    public void ShowWatching(IEnumerable<MonitorInfo> monitors, OverlayVisualState state = OverlayVisualState.Watching, string? setupMonitorId = null)
    {
        var desired = monitors.ToDictionary(m => m.Id, m => m, StringComparer.OrdinalIgnoreCase);

        foreach (var key in _borderWindows.Keys.Where(k => !desired.ContainsKey(k)).ToList())
        {
            _borderWindows[key].Close();
            _borderWindows.Remove(key);
        }

        foreach (var monitor in desired.Values)
        {
            if (!_borderWindows.TryGetValue(monitor.Id, out var window))
            {
                window = new BorderOverlayWindow();
                window.ApplyMonitor(monitor);
                window.Show();
                _borderWindows[monitor.Id] = window;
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

    public void UpdateCaptureRegionHints(
        IEnumerable<MonitorInfo> monitors,
        Func<MonitorInfo, IReadOnlyList<CaptureRegionOverlayItem>> buildForMonitor)
    {
        foreach (var monitor in monitors)
        {
            if (!_borderWindows.TryGetValue(monitor.Id, out var window))
            {
                continue;
            }

            var hints = _showCaptureRegions ? buildForMonitor(monitor) : Array.Empty<CaptureRegionOverlayItem>();
            window.SetCapturePreview(hints);
        }
    }

    public void ClearCaptureRegionHints()
    {
        foreach (var window in _borderWindows.Values)
        {
            window.SetCapturePreview(Array.Empty<CaptureRegionOverlayItem>());
        }
    }

    public void HideAll()
    {
        foreach (var window in _borderWindows.Values)
        {
            window.StopAnimation();
            window.Close();
        }

        _borderWindows.Clear();
    }
}