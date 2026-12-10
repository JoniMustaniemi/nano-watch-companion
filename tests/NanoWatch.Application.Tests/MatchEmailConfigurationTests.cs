using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Email;
using Xunit;

namespace NanoWatch.Application.Tests;

public class MatchEmailConfigurationTests
{
    [Fact]
    public void Blocks_when_smtp_not_configured()
    {
        var config = new AppConfig
        {
            MatchEmailSmtpHost = "",
            MatchEmailFrom = "a@gmail.com",
            MatchEmailPassword = "secret",
            MatchEmailDefaultTo = "me@gmail.com",
        };
        var rule = new WatchRule { EmailNotify = true };

        Assert.True(MatchEmailConfiguration.TryGetBlockReason(config, rule, out var reason));
        Assert.Contains("SMTP", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolves_per_rule_recipient_first()
    {
        var config = new AppConfig { MatchEmailDefaultTo = "default@test.com" };
        var rule = new WatchRule { EmailNotifyTo = "rule@test.com" };

        Assert.Equal("rule@test.com", MatchEmailConfiguration.ResolveRecipient(config, rule));
    }
}