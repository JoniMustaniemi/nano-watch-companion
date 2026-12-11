using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;

namespace NanoWatch.Domain.Abstractions;

public interface IMatchNtfyNotifier
{
    /// <summary>Sends a push via ntfy when server/topic are configured and the rule has ntfy notify enabled.</summary>
    Task<bool> TrySendMatchAsync(AppConfig config, WatchMatchEvent match, WatchRule rule, CancellationToken cancellationToken = default);

    Task SendTestAsync(AppConfig config, CancellationToken cancellationToken = default);
}