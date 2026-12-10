using System.Net;
using System.Net.Mail;
using System.Text;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;

namespace NanoWatch.Infrastructure.Email;

public sealed class SmtpMatchEmailNotifier : IMatchEmailNotifier
{
    public async Task<bool> TrySendMatchAsync(
        AppConfig config,
        WatchMatchEvent match,
        WatchRule rule,
        CancellationToken cancellationToken = default)
    {
        if (!rule.EmailNotify)
        {
            return false;
        }

        var to = ResolveRecipient(config, rule);
        if (string.IsNullOrWhiteSpace(to))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(config.MatchEmailFrom)
            || string.IsNullOrWhiteSpace(config.MatchEmailPassword)
            || string.IsNullOrWhiteSpace(config.MatchEmailSmtpHost))
        {
            return false;
        }

        var host = config.MatchEmailSmtpHost.Trim();
        var port = config.MatchEmailSmtpPort > 0 ? config.MatchEmailSmtpPort : 587;
        var from = config.MatchEmailFrom.Trim();

        var subject = $"Nano Watch: {match.RuleName}";
        var body = new StringBuilder()
            .AppendLine("Nano Watch detected a match for one of your watch rules.")
            .AppendLine()
            .AppendLine($"Rule: {match.RuleName}")
            .AppendLine($"Summary: {match.Summary}")
            .AppendLine($"Time (UTC): {match.At:u}")
            .AppendLine()
            .AppendLine("This is an automated message from Nano Watch on your PC.")
            .ToString();

        using var message = new MailMessage(from, to.Trim(), subject, body);
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(from, config.MatchEmailPassword),
        };

        await client.SendMailAsync(message, cancellationToken).ConfigureAwait(false);
        return true;
    }

    private static string? ResolveRecipient(AppConfig config, WatchRule rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.EmailNotifyTo))
        {
            return rule.EmailNotifyTo.Trim();
        }

        return string.IsNullOrWhiteSpace(config.MatchEmailDefaultTo)
            ? null
            : config.MatchEmailDefaultTo.Trim();
    }

    public async Task SendTestAsync(AppConfig config, string to, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(to))
        {
            throw new InvalidOperationException("Recipient address is required.");
        }

        if (string.IsNullOrWhiteSpace(config.MatchEmailFrom)
            || string.IsNullOrWhiteSpace(config.MatchEmailPassword)
            || string.IsNullOrWhiteSpace(config.MatchEmailSmtpHost))
        {
            throw new InvalidOperationException("Set SMTP host, Gmail address, and app password first.");
        }

        var host = config.MatchEmailSmtpHost.Trim();
        var port = config.MatchEmailSmtpPort > 0 ? config.MatchEmailSmtpPort : 587;
        var from = config.MatchEmailFrom.Trim();

        using var message = new MailMessage(
            from,
            to.Trim(),
            "Nano Watch — test email",
            "If you received this, match alerts from Nano Watch can reach your inbox.");
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(from, config.MatchEmailPassword),
        };

        await client.SendMailAsync(message, cancellationToken).ConfigureAwait(false);
    }
}