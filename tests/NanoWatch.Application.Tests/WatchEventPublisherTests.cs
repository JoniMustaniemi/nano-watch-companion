using NanoWatch.Application.Nano;
using NanoWatch.Application.Tests.Support;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;
using Xunit;

namespace NanoWatch.Application.Tests;

public class WatchEventPublisherTests
{
    [Fact]
    public async Task PublishMatch_enqueues_when_api_fails()
    {
        var api = new FakeNanoApiClient { PostSucceeds = false };
        var queue = new InMemoryEventQueueStore();
        var publisher = new WatchEventPublisher(api, queue);
        var config = new AppConfig { NanoApiBase = "http://nano.local" };
        var rule = new WatchRule { Id = "r1", Name = "Rule", NotifyNano = true };
        var match = new WatchMatchEvent
        {
            EventId = "e1",
            RuleId = "r1",
            RuleName = "Rule",
            MonitorId = "m1",
            Summary = "test",
        };

        var ok = await publisher.PublishMatchAsync(config, match, rule);
        Assert.False(ok);
        Assert.Equal(1, queue.Count);
    }

    [Fact]
    public async Task ReplayQueued_clears_queue_on_success()
    {
        var api = new FakeNanoApiClient { PostSucceeds = false };
        var queue = new InMemoryEventQueueStore();
        var publisher = new WatchEventPublisher(api, queue);
        var config = new AppConfig { NanoApiBase = "http://nano.local" };
        var rule = new WatchRule { Id = "r1", Name = "Rule", NotifyNano = true };
        var match = new WatchMatchEvent
        {
            EventId = "e1",
            RuleId = "r1",
            RuleName = "Rule",
            MonitorId = "m1",
            Summary = "test",
        };

        _ = await publisher.PublishMatchAsync(config, match, rule);
        Assert.Equal(1, queue.Count);

        api.PostSucceeds = true;
        var replayed = await publisher.ReplayQueuedAsync(config);
        Assert.Equal(1, replayed);
        Assert.Equal(0, queue.Count);
    }
}