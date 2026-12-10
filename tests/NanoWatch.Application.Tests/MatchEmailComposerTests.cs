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
    public void Region_change_generic_body_with_source_line()
    {
        var match = new WatchMatchEvent
        {
            EventId = "e",
            RuleId = "r",
            RuleName = "New message in ODOO",
            MonitorId = "m",
            Summary = "Region changed.",
        };

        Assert.Equal("Mail from Nano", MatchEmailComposer.Subject(match));
        AssertEmailBody(
            """
            Hello.

            Pixels shifted. You asked to be told.

            Source: New message in ODOO

            — Nano
            """,
            MatchEmailComposer.Body(match));
    }

    [Fact]
    public void Region_change_source_uses_rule_name_for_message_watcher()
    {
        var match = new WatchMatchEvent
        {
            EventId = "e",
            RuleId = "r",
            RuleName = "Message watcher",
            MonitorId = "m",
            Summary = "Region changed.",
        };

        var body = MatchEmailComposer.Body(match);
        Assert.Contains("Source: Message watcher", body);
        Assert.DoesNotContain("Message watcher spotted", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Test_email_helpers_use_nano_not_app_name()
    {
        Assert.Equal("Nano — test", MatchEmailComposer.TestSubject());
        var body = MatchEmailComposer.TestBody();
        Assert.Contains("— Nano", body);
        Assert.DoesNotContain("Nano Watch", body, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertEmailBody(string expected, string actual) =>
        Assert.Equal(NormalizeLf(expected), NormalizeLf(actual));

    private static string NormalizeLf(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    private static WatchMatchEvent OutlookMailMatch() => new()
    {
        EventId = "evt1",
        RuleId = "r1",
        RuleName = "Outlook — unread appeared",
        MonitorId = "m1",
        Summary = "Outlook - Mail",
    };
}