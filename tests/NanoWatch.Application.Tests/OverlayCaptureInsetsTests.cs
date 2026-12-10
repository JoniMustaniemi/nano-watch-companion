using NanoWatch.Application.Regions;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;
using Xunit;

namespace NanoWatch.Application.Tests;

public class OverlayCaptureInsetsTests
{
    private static readonly MonitorInfo Hd = new("m", "D", 0, 0, 1920, 1080, true);

    [Fact]
    public void ExcludeOverlayChrome_pulls_edge_touching_crops_inward()
    {
        var full = NormalizedRect.Full;
        var inset = OverlayCaptureInsets.ExcludeOverlayChrome(full, Hd);
        var (x, y, w, h) = inset.ToPixels(Hd.Width, Hd.Height);
        Assert.True(x >= 30);
        Assert.True(y >= 30);
        Assert.True(x + w <= Hd.Width - 30);
        Assert.True(y + h <= Hd.Height - 30);
    }

    [Fact]
    public void ExcludeOverlayChrome_leaves_interior_badge_untouched()
    {
        var badge = new NormalizedRect(0.05, 0.2, 0.1, 0.08);
        var result = OverlayCaptureInsets.ExcludeOverlayChrome(badge, Hd);
        Assert.Equal(badge, result);
    }
}