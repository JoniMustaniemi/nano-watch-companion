using NanoWatch.Domain.Models;

namespace NanoWatch.Infrastructure.Email;

public static class MatchEmailConfiguration
{
    public static bool TryGetBlockReason(AppConfig config, WatchRule rule, out string reason)
    {
        if (!rule.EmailNotify)
        {
            reason = "email notify is off for this rule";
            return true;
        }

        if (string.IsNullOrWhiteSpace(ResolveRecipient(config, rule)))
        {
            reason = "no recipient (set “Email to” on the rule or default address in Nano settings)";
            return true;
        }

        if (string.IsNullOrWhiteSpace(config.MatchEmailSmtpHost))
        {
            reason = "SMTP host not set (Nano settings → Match email)";
            return true;
        }

        if (string.IsNullOrWhiteSpace(config.MatchEmailFrom))
        {
            reason = "Gmail “send from” address not set";
            return true;
        }

        if (string.IsNullOrWhiteSpace(config.MatchEmailPassword))
        {
            reason = "app password not set (Nano settings → Match email)";
            return true;
        }

        reason = "";
        return false;
    }

    public static string? ResolveRecipient(AppConfig config, WatchRule rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.EmailNotifyTo))
        {
            return rule.EmailNotifyTo.Trim();
        }

        return string.IsNullOrWhiteSpace(config.MatchEmailDefaultTo)
            ? null
            : config.MatchEmailDefaultTo.Trim();
    }
}