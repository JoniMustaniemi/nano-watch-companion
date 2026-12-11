using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Ntfy;
using Xunit;

namespace NanoWatch.Application.Tests;

public class NtfyMatchConfigurationTests
{
    [Fact]
    public void Blocks_when_topic_missing()
    {
        var config = new AppConfig { MatchNtfyServerUrl = "https://ntfy.sh", MatchNtfyTopic = null };
        var rule = new WatchRule { NtfyNotify = true };

        Assert.True(NtfyMatchConfiguration.TryGetBlockReason(config, rule, out var reason));
        Assert.Contains("topic", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Blocks_when_server_invalid()
    {
        var config = new AppConfig { MatchNtfyServerUrl = "not-a-url", MatchNtfyTopic = "secret-topic" };
        var rule = new WatchRule { NtfyNotify = true };

        Assert.True(NtfyMatchConfiguration.TryGetBlockReason(config, rule, out var reason));
        Assert.Contains("server", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolves_per_rule_topic_first()
    {
        var config = new AppConfig { MatchNtfyTopic = "global-topic" };
        var rule = new WatchRule { NtfyTopic = "rule-topic" };

        Assert.Equal("rule-topic", NtfyMatchConfiguration.ResolveTopic(config, rule));
    }

    [Fact]
    public void BuildPublishUri_combines_server_and_topic()
    {
        var config = new AppConfig { MatchNtfyServerUrl = "https://ntfy.sh/", MatchNtfyTopic = "my-alerts" };
        var rule = new WatchRule { NtfyNotify = true };

        Assert.True(NtfyMatchConfiguration.TryBuildPublishUri(config, rule, out var uri));
        Assert.Equal("https://ntfy.sh/my-alerts", uri.ToString());
    }

    [Fact]
    public void Blocks_server_url_with_embedded_credentials()
    {
        var config = new AppConfig
        {
            MatchNtfyServerUrl = "https://user:pass@ntfy.sh",
            MatchNtfyTopic = "topic",
        };
        var rule = new WatchRule { NtfyNotify = true };

        Assert.True(NtfyMatchConfiguration.TryGetBlockReason(config, rule, out _));
    }

    [Fact]
    public void ResolvePriority_defaults_invalid_to_high()
    {
        var config = new AppConfig { MatchNtfyPriority = "nope" };
        Assert.Equal("high", NtfyMatchConfiguration.ResolvePriority(config));
    }
}