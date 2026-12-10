using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Nano;

namespace NanoWatch.Application.Nano;

public sealed class WatchEventPublisher : IWatchEventPublisher
{
    private readonly INanoApiClient _api;
    private readonly IEventQueueStore _queue;

    public WatchEventPublisher(INanoApiClient api, IEventQueueStore queue)
    {
        _api = api;
        _queue = queue;
    }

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

    public Task<int> ReplayQueuedAsync(AppConfig config, CancellationToken cancellationToken = default) =>
        _api.ReplayQueuedEventsAsync(config, _queue, cancellationToken);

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
}