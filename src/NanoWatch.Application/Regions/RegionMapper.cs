using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Application.Regions;

public static class RegionMapper
{
    public static (int X, int Y, int Width, int Height) ToPixelRect(
        NormalizedRect region,
        MonitorInfo monitor,
        bool excludeOverlayChrome = false)
    {
        var crop = excludeOverlayChrome
            ? OverlayCaptureInsets.ExcludeOverlayChrome(region, monitor)
            : region;
        var (x, y, w, h) = crop.ToPixels(monitor.Width, monitor.Height);
        w = Math.Min(w, monitor.Width - x);
        h = Math.Min(h, monitor.Height - y);
        w = Math.Max(1, w);
        h = Math.Max(1, h);
        return (x, y, w, h);
    }
}