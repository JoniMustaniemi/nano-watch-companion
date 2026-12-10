using NanoWatch.Application.Engine;
using Xunit;

namespace NanoWatch.Application.Tests;

public class RegionChangeDetectorTests
{
    [Fact]
    public void HasChanged_returns_false_for_identical_bytes()
    {
        var bytes = new byte[] { 10, 20, 30, 40, 50 };
        Assert.False(RegionChangeDetector.HasChanged(bytes, bytes, sensitivity: 5));
    }

    [Fact]
    public void HasChanged_returns_true_when_lengths_differ()
    {
        Assert.True(RegionChangeDetector.HasChanged(new byte[] { 1 }, new byte[] { 1, 2 }, sensitivity: 5));
    }

    [Fact]
    public void HasChanged_returns_true_for_large_pixel_delta()
    {
        var previous = Enumerable.Repeat((byte)0, 400).ToArray();
        var current = Enumerable.Repeat((byte)255, 400).ToArray();
        Assert.True(RegionChangeDetector.HasChanged(previous, current, sensitivity: 5));
    }
}