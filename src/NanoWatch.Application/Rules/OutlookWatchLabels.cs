using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Rules;

public static class OutlookWatchLabels
{
    public const string NewMailAlert = "Outlook - Mail";

    public static bool IsNewMailAlert(string? text) =>
        string.Equals(text, NewMailAlert, StringComparison.Ordinal);

    public static string DisplayName(WatchRule rule) =>
        rule.ConditionType == WatchConditionType.OutlookEmptyInboxCleared
            ? NewMailAlert
            : rule.Name.Trim();
}