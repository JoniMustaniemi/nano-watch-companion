using NanoWatch.Domain.Events;
using NanoWatch.Infrastructure.Email;
using Xunit;

namespace NanoWatch.Application.Tests;

public class MatchEmailComposerTests
{
    [Fact]
    public void Outlook_mail_subject_and_body_use_nano_branding()
    {
        var match = OutlookMailMatch();

        Assert.Equal("Mail from Nano", MatchEmailComposer.Subject(match));
        var body = MatchEmailComposer.Body(match);
        Assert.DoesNotContain("rule", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(match.EventId, body, StringComparison.Ordinal);
        Assert.Contains("mail", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("— Nano", body);
    }

    [Fact]
    public void Non_outlook_summary_subject_appends_from_nano()
    {
        var match = new WatchMatchEvent
        {
            EventId = "e",
            RuleId = "r",
            RuleName = "Build failed",
            MonitorId = "m",
            Summary = "CI — red",
        };

        Assert.Equal("CI — red from Nano", MatchEmailComposer.Subject(match));
        Assert.Contains("CI — red", MatchEmailComposer.Body(match));
    }

    [Fact]
    public void Empty_summary_subject_defaults_to_from_nano()
    {
        var match = new WatchMatchEvent
        {
            EventId = "e",
            RuleId = "r",
            RuleName = "x",
            MonitorId = "m",
            Summary = "",
        };

        Assert.Equal("From Nano", MatchEmailComposer.Subject(match));
        Assert.Contains("Something on your screen shifted", MatchEmailComposer.Body(match));
    }

    [Fact]
    public void Region_change_summary_uses_change_line()
    {
        var match = new WatchMatchEvent
        {
            EventId = "e",
            RuleId = "r",
            RuleName = "x",
            MonitorId = "m",
            Summary = "Region change detected",
        };

        var body = MatchEmailComposer.Body(match);
        Assert.Contains("It changed", body);
        Assert.Equal("Region change detected from Nano", MatchEmailComposer.Subject(match));
    }

    [Fact]
    public void Test_email_helpers_use_nano_not_app_name()
    {
        Assert.Equal("Nano — test", MatchEmailComposer.TestSubject());
        var body = MatchEmailComposer.TestBody();
        Assert.Contains("— Nano", body);
        Assert.DoesNotContain("Nano Watch", body, StringComparison.OrdinalIgnoreCase);
    }

    private static WatchMatchEvent OutlookMailMatch() => new()
    {
        EventId = "evt1",
        RuleId = "r1",
        RuleName = "Outlook — unread appeared",
        MonitorId = "m1",
        Summary = "Outlook - Mail",
    };
}