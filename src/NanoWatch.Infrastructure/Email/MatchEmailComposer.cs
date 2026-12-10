using NanoWatch.Domain.Events;

namespace NanoWatch.Infrastructure.Email;

public static class MatchEmailComposer
{
    public static string Subject(WatchMatchEvent match)
    {
        if (IsOutlookMail(match.Summary))
        {
            return "Mail from Nano";
        }

        return string.IsNullOrWhiteSpace(match.Summary) ? "From Nano" : $"{match.Summary} from Nano";
    }

    public static string Body(WatchMatchEvent match) =>
        $"Hello.\n\n{LineFor(match.Summary)}\n\n— Nano";

    public static string TestSubject() => "Nano — test";

    public static string TestBody() =>
        """
        Hello.

        Your email alerts work. Try to look surprised.

        — Nano
        """;

    private static string LineFor(string? summary)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            return "Something on your screen shifted. You wanted to know. Here I am.";
        }

        if (IsOutlookMail(summary))
        {
            return "There is mail. Your unread pile is no longer pretending to be empty.";
        }

        if (summary.Contains("region", StringComparison.OrdinalIgnoreCase)
            || summary.Contains("change", StringComparison.OrdinalIgnoreCase))
        {
            return "That thing you are watching on screen? It changed. You are welcome.";
        }

        return $"{summary} — that is what I am seeing. You may proceed accordingly.";
    }

    private static bool IsOutlookMail(string? summary) =>
        !string.IsNullOrWhiteSpace(summary)
        && summary.Contains("Outlook", StringComparison.OrdinalIgnoreCase)
        && summary.Contains("Mail", StringComparison.OrdinalIgnoreCase);
}