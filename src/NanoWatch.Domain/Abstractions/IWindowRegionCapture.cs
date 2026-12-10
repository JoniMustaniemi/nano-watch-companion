using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Domain.Abstractions;

/// <summary>
/// Captures a region of a specific window (via PrintWindow), even when that window is not foreground.
/// </summary>
public interface IWindowRegionCapture
{
    bool TryCapture(
        MonitorInfo monitor,
        string windowTitleContains,
        NormalizedRect region,
        out byte[] pngBytes);

    /// <summary>Monitor-relative pixel rect used for capture (window-mapped when possible, else screen fallback).</summary>
    bool TryGetRegionOnMonitor(
        MonitorInfo monitor,
        string? windowTitleContains,
        NormalizedRect region,
        NormalizedRect screenFallback,
        out int x,
        out int y,
        out int width,
        out int height);
}