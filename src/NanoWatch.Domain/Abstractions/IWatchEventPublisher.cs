using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;

namespace NanoWatch.Domain.Abstractions;

public interface IWatchEventPublisher
{
    Task<bool> PublishMatchAsync(
        AppConfig config,
        WatchMatchEvent match,
        WatchRule rule,
        CancellationToken cancellationToken = default);

    Task<int> ReplayQueuedAsync(AppConfig config, CancellationToken cancellationToken = default);
}