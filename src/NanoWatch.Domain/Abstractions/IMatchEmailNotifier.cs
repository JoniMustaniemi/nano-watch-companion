using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;

namespace NanoWatch.Domain.Abstractions;

public interface IMatchEmailNotifier
{
    /// <summary>Sends a short alert when SMTP is configured and the rule has email notify enabled.</summary>
    Task<bool> TrySendMatchAsync(AppConfig config, WatchMatchEvent match, WatchRule rule, CancellationToken cancellationToken = default);

    Task SendTestAsync(AppConfig config, string to, CancellationToken cancellationToken = default);
}