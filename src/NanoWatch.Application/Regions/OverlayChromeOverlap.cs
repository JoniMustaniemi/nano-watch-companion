using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Regions;

/// <summary>
/// Approximate normalized monitor area covered by the top "Nano is watching" chrome (generous bounds).
/// </summary>
public static class OverlayChromeOverlap
{
    public static readonly NormalizedRect WatchLabelChrome = new(0.25, 0, 0.5, 0.09);

    public static bool CaptureRegionMayIncludeOverlayLabel(NormalizedRect captureRegion) =>
        captureRegion.Intersects(WatchLabelChrome);
}