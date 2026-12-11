using NanoWatch.Domain.Events;
using NanoWatch.Infrastructure.Email;
using NanoWatch.Infrastructure.Ntfy;
using Xunit;

namespace NanoWatch.Application.Tests;

public class NtfyMatchComposerTests
{
    [Fact]
    public void Title_matches_email_subject()
    {
        var match = new WatchMatchEvent
        {
            EventId = "e1",
            RuleId = "r1",
            RuleName = "Main CI",
            MonitorId = "m1",
            Summary = "Region changed.",
        };

        Assert.Equal(MatchEmailComposer.Subject(match), NtfyMatchComposer.Title(match));
    }

    [Fact]
    public void Body_matches_email_body()
    {
        var match = new WatchMatchEvent
        {
            EventId = "e1",
            RuleId = "r1",
            RuleName = "Deploy",
            MonitorId = "m1",
            Summary = "Build failed",
        };

        Assert.Equal(MatchEmailComposer.Body(match), NtfyMatchComposer.Body(match));
    }

    [Fact]
    public void Test_messages_match_email_test_helpers()
    {
        Assert.Equal(MatchEmailComposer.TestSubject(), NtfyMatchComposer.TestTitle());
        Assert.Equal(MatchEmailComposer.TestBody(), NtfyMatchComposer.TestBody());
    }
}