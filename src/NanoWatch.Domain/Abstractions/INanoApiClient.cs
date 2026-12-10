using NanoWatch.Domain.Models;
using NanoWatch.Domain.Nano;

namespace NanoWatch.Domain.Abstractions;

public interface INanoApiClient
{
    Task<bool> HealthOkAsync(AppConfig config, CancellationToken cancellationToken = default);
    Task<bool> PostWatchEventAsync(AppConfig config, WatchEventPayload payload, CancellationToken cancellationToken = default);
    Task<bool> PostHeartbeatAsync(AppConfig config, object payload, CancellationToken cancellationToken = default);
    Task<int> ReplayQueuedEventsAsync(
        AppConfig config,
        IEventQueueStore queue,
        CancellationToken cancellationToken = default);
}