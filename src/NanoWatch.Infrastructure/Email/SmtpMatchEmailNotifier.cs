using System.Net;
using System.Net.Mail;
using System.Net.Mime;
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
        if (MatchEmailConfiguration.TryGetBlockReason(config, rule, out _))
        {
            return false;
        }

        var to = MatchEmailConfiguration.ResolveRecipient(config, rule)!;
        var host = config.MatchEmailSmtpHost!.Trim();
        var port = config.MatchEmailSmtpPort > 0 ? config.MatchEmailSmtpPort : 587;
        var from = config.MatchEmailFrom!.Trim();

        var subject = MatchEmailComposer.Subject(match);
        var body = MatchEmailComposer.Body(match);

        using var message = new MailMessage(from, to, subject, body)
        {
            IsBodyHtml = false,
        };

        if (config.SendThumbnailOnMatch
            && match.ThumbnailPng is { Length: > 0 } png)
        {
            var stream = new MemoryStream(png);
            var attachment = new Attachment(stream, "capture.png", MediaTypeNames.Image.Png);
            message.Attachments.Add(attachment);
        }

        using var client = CreateClient(host, port, from, config.MatchEmailPassword!);
        await client.SendMailAsync(message, cancellationToken).ConfigureAwait(false);
        return true;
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
            throw new InvalidOperationException("Set SMTP host, Gmail address, and app password first, then Save.");
        }

        var host = config.MatchEmailSmtpHost.Trim();
        var port = config.MatchEmailSmtpPort > 0 ? config.MatchEmailSmtpPort : 587;
        var from = config.MatchEmailFrom.Trim();

        using var message = new MailMessage(
            from,
            to.Trim(),
            MatchEmailComposer.TestSubject(),
            MatchEmailComposer.TestBody());
        using var client = CreateClient(host, port, from, config.MatchEmailPassword);
        await client.SendMailAsync(message, cancellationToken).ConfigureAwait(false);
    }

    private static SmtpClient CreateClient(string host, int port, string from, string password) =>
        new(host, port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(from, password),
            Timeout = 30_000,
        };
}