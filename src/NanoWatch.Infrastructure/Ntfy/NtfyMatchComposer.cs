using NanoWatch.Domain.Events;
using NanoWatch.Infrastructure.Email;

namespace NanoWatch.Infrastructure.Ntfy;

/// <summary>Match alert text for ntfy (title + body mirror <see cref="MatchEmailComposer"/>).</summary>
public static class NtfyMatchComposer
{
    public static string Title(WatchMatchEvent match) => MatchEmailComposer.Subject(match);

    public static string Body(WatchMatchEvent match) => MatchEmailComposer.Body(match);

    public static string TestTitle() => MatchEmailComposer.TestSubject();

    public static string TestBody() => MatchEmailComposer.TestBody();
}