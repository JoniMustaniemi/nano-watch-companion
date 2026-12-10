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
}