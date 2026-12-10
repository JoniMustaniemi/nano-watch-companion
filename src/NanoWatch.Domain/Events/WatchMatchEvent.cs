namespace NanoWatch.Domain.Events;

public sealed class WatchMatchEvent
{
    public required string EventId { get; init; }
    public required string RuleId { get; init; }
    public required string RuleName { get; init; }
    public required string MonitorId { get; init; }
    public required string Summary { get; init; }
    public DateTimeOffset At { get; init; } = DateTimeOffset.UtcNow;
    public byte[]? ThumbnailPng { get; init; }
}