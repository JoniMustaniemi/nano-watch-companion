using NanoWatch.Core.Engine;
using NanoWatch.Core.Models;
using NanoWatch.Core.Storage;

namespace NanoWatch.Core.Nano;

public sealed class WatchEventPublisher : IDisposable
{
    private readonly NanoApiClient _api = new();
    private readonly EventQueueStore _queue = new();

    public async Task<bool> PublishMatchAsync(
        AppConfig config,
        WatchMatchEvent match,
        WatchRule rule,
        CancellationToken cancellationToken = default)
    {
        if (!rule.NotifyNano || string.IsNullOrWhiteSpace(config.NanoApiBase))
        {
            return false;
        }

        var payload = ToPayload(config, match, rule);
        if (await _api.PostWatchEventAsync(config, payload, cancellationToken).ConfigureAwait(false))
        {
            return true;
        }

        _queue.Enqueue(payload);
        return false;
    }

    public Task<int> ReplayQueuedAsync(AppConfig config, CancellationToken cancellationToken = default)
    {
        return _api.ReplayQueuedEventsAsync(config, _queue, cancellationToken);
    }

    public static WatchEventPayload ToPayload(AppConfig config, WatchMatchEvent match, WatchRule rule)
    {
        string? thumb = null;
        if (config.SendThumbnailOnMatch && match.ThumbnailPng is { Length: > 0 })
        {
            thumb = Convert.ToBase64String(match.ThumbnailPng);
        }

        return new WatchEventPayload
        {
            EventId = match.EventId,
            DeviceId = config.DeviceId,
            RuleId = rule.Id,
            RuleName = rule.Name,
            MonitorId = match.MonitorId,
            Type = "match",
            Summary = match.Summary,
            At = match.At.UtcDateTime.ToString("O"),
            ThumbnailBase64 = thumb,
        };
    }

    public void Dispose() => _api.Dispose();
}