using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Application.Regions;

/// <summary>
/// Crops monitor captures inward so animated Nano border chrome is never in the bitmap.
/// Window (PrintWindow) captures are unchanged — the overlay is a separate topmost window.
/// </summary>
public static class OverlayCaptureInsets
{
    private const double MinMarginPx = 34;
    private const double MinMarginFraction = 0.024;

    /// <summary>Default inset preset (~34px at 1080p, scales on larger displays).</summary>
    public static readonly NormalizedRect RecommendedScreenInset = NormalizedRect.ScreenCaptureInset;

    public static int MarginPixels(MonitorInfo monitor) =>
        (int)Math.Ceiling(Math.Max(MinMarginPx, Math.Min(monitor.Width, monitor.Height) * MinMarginFraction));

    public static NormalizedRect ForMonitor(MonitorInfo monitor)
    {
        var margin = MarginPixels(monitor);
        var left = margin / (double)monitor.Width;
        var top = margin / (double)monitor.Height;
        var right = margin / (double)monitor.Width;
        var bottom = margin / (double)monitor.Height;
        return new NormalizedRect(left, top, 1 - left - right, 1 - top - bottom);
    }

    public static NormalizedRect ExcludeOverlayChrome(NormalizedRect region, MonitorInfo monitor)
    {
        if (monitor.Width < 1 || monitor.Height < 1)
        {
            return region;
        }

        var margin = MarginPixels(monitor);
        var (x, y, w, h) = region.ToPixels(monitor.Width, monitor.Height);
        const int edgeTolerance = 3;
        var touchesEdge = x <= edgeTolerance
            || y <= edgeTolerance
            || x + w >= monitor.Width - edgeTolerance
            || y + h >= monitor.Height - edgeTolerance;
        if (!touchesEdge)
        {
            return region;
        }

        if (x <= edgeTolerance)
        {
            var inset = margin - x;
            if (inset > 0)
            {
                x += inset;
                w -= inset;
            }
        }

        if (y <= edgeTolerance)
        {
            var inset = margin - y;
            if (inset > 0)
            {
                y += inset;
                h -= inset;
            }
        }

        var right = x + w;
        if (right >= monitor.Width - edgeTolerance)
        {
            var inset = right - (monitor.Width - margin);
            if (inset > 0)
            {
                w -= inset;
            }
        }

        var bottom = y + h;
        if (bottom >= monitor.Height - edgeTolerance)
        {
            var inset = bottom - (monitor.Height - margin);
            if (inset > 0)
            {
                h -= inset;
            }
        }

        w = Math.Max(1, Math.Min(w, monitor.Width - x));
        h = Math.Max(1, Math.Min(h, monitor.Height - y));
        return FromPixels(x, y, w, h, monitor.Width, monitor.Height);
    }

    private static NormalizedRect FromPixels(int x, int y, int w, int h, int monitorWidth, int monitorHeight) =>
        new(
            x / (double)monitorWidth,
            y / (double)monitorHeight,
            w / (double)monitorWidth,
            h / (double)monitorHeight);
}