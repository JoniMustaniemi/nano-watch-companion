namespace NanoWatch.Domain.Nano;

public sealed class WatchEventPayload
{
    public required string EventId { get; init; }
    public required string DeviceId { get; init; }
    public required string RuleId { get; init; }
    public required string RuleName { get; init; }
    public required string MonitorId { get; init; }
    public required string Type { get; init; }
    public required string Summary { get; init; }
    public required string At { get; init; }
    public string? ThumbnailBase64 { get; init; }
}