using NanoWatch.Application.Engine;
using Xunit;

namespace NanoWatch.Application.Tests;

public class CooldownTrackerTests
{
    [Fact]
    public void TryAcquire_blocks_second_call_within_cooldown()
    {
        var tracker = new CooldownTracker();
        Assert.True(tracker.TryAcquire("rule-a", cooldownSeconds: 60));
        Assert.False(tracker.TryAcquire("rule-a", cooldownSeconds: 60));
    }

    [Fact]
    public void TryAcquire_allows_when_cooldown_zero()
    {
        var tracker = new CooldownTracker();
        Assert.True(tracker.TryAcquire("rule-b", cooldownSeconds: 0));
        Assert.True(tracker.TryAcquire("rule-b", cooldownSeconds: 0));
    }
}