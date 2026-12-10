using NanoWatch.Domain.Models;
using Xunit;

namespace NanoWatch.Application.Tests;

public class NormalizedRectTests
{
    [Fact]
    public void ToPixels_maps_normalized_region()
    {
        var rect = new NormalizedRect(0.1, 0.2, 0.5, 0.25);
        var (x, y, w, h) = rect.ToPixels(1000, 800);
        Assert.Equal(100, x);
        Assert.Equal(160, y);
        Assert.Equal(500, w);
        Assert.Equal(200, h);
    }
}