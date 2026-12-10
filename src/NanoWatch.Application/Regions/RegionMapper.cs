using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Application.Regions;

public static class RegionMapper
{
    public static (int X, int Y, int Width, int Height) ToPixelRect(
        NormalizedRect region,
        MonitorInfo monitor)
    {
        var (x, y, w, h) = region.ToPixels(monitor.Width, monitor.Height);
        w = Math.Min(w, monitor.Width - x);
        h = Math.Min(h, monitor.Height - y);
        w = Math.Max(1, w);
        h = Math.Max(1, h);
        return (x, y, w, h);
    }
}