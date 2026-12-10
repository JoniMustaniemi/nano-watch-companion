using NanoWatch.Domain.Events;

namespace NanoWatch.Infrastructure.Email;

public static class MatchEmailComposer
{
    public static string Subject(WatchMatchEvent match)
    {
        if (IsOutlookMail(match.Summary) || IsRegionChanged(match.Summary))
        {
            return "Mail from Nano";
        }

        return string.IsNullOrWhiteSpace(match.Summary) ? "From Nano" : $"{match.Summary} from Nano";
    }

    public static string Body(WatchMatchEvent match)
    {
        if (IsRegionChanged(match.Summary))
        {
            return RegionChangedBody(match);
        }

        return $"Hello.\n\n{LineFor(match)}\n\n— Nano";
    }

    public static string TestSubject() => "Nano — test";

    public static string TestBody() =>
        """
        Hello.

        Your email alerts work. Try to look surprised.

        — Nano
        """;

    private static string LineFor(WatchMatchEvent match)
    {
        var summary = match.Summary;
        if (string.IsNullOrWhiteSpace(summary))
        {
            return "Something on your screen shifted. You wanted to know. Here I am.";
        }

        if (IsOutlookMail(summary))
        {
            return "There is mail. Your unread pile is no longer pretending to be empty.";
        }

        return $"{summary} — that is what I am seeing. You may proceed accordingly.";
    }

    private static string RegionChangedBody(WatchMatchEvent match)
    {
        const string line = "Pixels shifted. You asked to be told.";
        var label = match.RuleName?.Trim();
        if (string.IsNullOrEmpty(label))
        {
            return $"Hello.\n\n{line}\n\n— Nano";
        }

        return $"Hello.\n\n{line}\n\nSource: {label}\n\n— Nano";
    }

    private static bool IsRegionChanged(string? summary) =>
        string.Equals(summary?.Trim(), "Region changed.", StringComparison.OrdinalIgnoreCase);

    private static bool IsOutlookMail(string? summary) =>
        !string.IsNullOrWhiteSpace(summary)
        && summary.Contains("Outlook", StringComparison.OrdinalIgnoreCase)
        && summary.Contains("Mail", StringComparison.OrdinalIgnoreCase);
}