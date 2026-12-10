using NanoWatch.Application.Regions;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.App.Services;

public sealed class CaptureRegionDebugMapper
{
    private readonly IWindowRegionCapture _windowCapture;
    private readonly IMonitorProvider _monitors;

    public CaptureRegionDebugMapper(IWindowRegionCapture windowCapture, IMonitorProvider monitors)
    {
        _windowCapture = windowCapture;
        _monitors = monitors;
    }

    public IReadOnlyList<CaptureRegionOverlayItem> ForMonitor(
        MonitorInfo monitor,
        IEnumerable<WatchRule> rules,
        IReadOnlyList<MonitorInfo> watchedMonitors)
    {
        var items = new List<CaptureRegionOverlayItem>();
        foreach (var rule in rules)
        {
            if (!rule.Enabled || !RuleAppliesToMonitor(rule, monitor, watchedMonitors))
            {
                continue;
            }

            var calcMonitor = _monitors.FindById(rule.MonitorId) ?? monitor;

            if (TryPrimaryPreviewRect(monitor, calcMonitor, rule, out var rx, out var ry, out var rw, out var rh))
            {
                items.Add(new CaptureRegionOverlayItem($"{rule.Name} · capture", rx, ry, rw, rh, CaptureRegionOverlayKind.Primary));
            }

            if (!string.IsNullOrWhiteSpace(rule.ReportOnlyIfTextPattern)
                && TryRect(
                    calcMonitor,
                    rule.CaptureWindowTitleContains,
                    rule.ReportOnlyIfRegion is { Width: > 0 } ? rule.ReportOnlyIfRegion : new NormalizedRect(0.32, 0.09, 0.68, 0.11),
                    rule.ReportOnlyIfScreenRegion is { Width: > 0 }
                        ? rule.ReportOnlyIfScreenRegion
                        : new NormalizedRect(0.17, 0.10, 0.48, 0.13),
                    out var gx,
                    out var gy,
                    out var gw,
                    out var gh))
            {
                items.Add(new CaptureRegionOverlayItem($"{rule.Name} · OCR gate", gx, gy, gw, gh, CaptureRegionOverlayKind.Gate));
            }
        }

        return items;
    }

    private bool RuleAppliesToMonitor(WatchRule rule, MonitorInfo watched, IReadOnlyList<MonitorInfo> watchedMonitors)
    {
        if (string.Equals(rule.MonitorId, watched.Id, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (_monitors.FindById(rule.MonitorId) is not null)
        {
            return false;
        }

        // Stale rules.json monitor id — preview on first watched display only.
        return watchedMonitors.Count > 0
            && string.Equals(watchedMonitors[0].Id, watched.Id, StringComparison.OrdinalIgnoreCase);
    }

    private bool TryPrimaryPreviewRect(
        MonitorInfo watchedMonitor,
        MonitorInfo ruleMonitor,
        WatchRule rule,
        out double x,
        out double y,
        out double width,
        out double height)
    {
        var region = rule.Region;
        if (region is not { Width: > 0, Height: > 0 })
        {
            x = y = width = height = 0;
            return false;
        }

        if (!string.IsNullOrWhiteSpace(rule.CaptureWindowTitleContains)
            && _windowCapture.TryGetRegionOnMonitor(ruleMonitor, rule.CaptureWindowTitleContains, region, rule.RegionScreenFallback, out var wx, out var wy, out var ww, out var wh)
            && ww > 0
            && wh > 0)
        {
            x = wx;
            y = wy;
            width = ww;
            height = wh;
            return true;
        }

        var screenRegion = rule.RegionScreenFallback is { Width: > 0, Height: > 0 }
            ? rule.RegionScreenFallback
            : region;
        var (px, py, pw, ph) = RegionMapper.ToPixelRect(screenRegion, watchedMonitor, excludeOverlayChrome: true);
        x = px;
        y = py;
        width = pw;
        height = ph;
        return pw > 0 && ph > 0;
    }

    private bool TryRect(
        MonitorInfo monitor,
        string? windowTitle,
        NormalizedRect region,
        NormalizedRect screenFallback,
        out double x,
        out double y,
        out double width,
        out double height)
    {
        if (region is not { Width: > 0, Height: > 0 })
        {
            x = y = width = height = 0;
            return false;
        }

        if (_windowCapture.TryGetRegionOnMonitor(monitor, windowTitle, region, screenFallback, out var px, out var py, out var pw, out var ph)
            && pw > 0
            && ph > 0)
        {
            x = px;
            y = py;
            width = pw;
            height = ph;
            return true;
        }

        var onScreen = screenFallback is { Width: > 0, Height: > 0 } ? screenFallback : region;
        (px, py, pw, ph) = RegionMapper.ToPixelRect(onScreen, monitor, excludeOverlayChrome: true);
        if (pw <= 0 || ph <= 0)
        {
            x = y = width = height = 0;
            return false;
        }

        x = px;
        y = py;
        width = pw;
        height = ph;
        return true;
    }
}