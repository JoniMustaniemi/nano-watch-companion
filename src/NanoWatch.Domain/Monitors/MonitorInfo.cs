namespace NanoWatch.Domain.Monitors;

public sealed record MonitorInfo(
    string Id,
    string DisplayName,
    int X,
    int Y,
    int Width,
    int Height,
    bool IsPrimary);