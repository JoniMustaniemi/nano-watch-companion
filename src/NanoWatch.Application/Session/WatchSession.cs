namespace NanoWatch.Application.Session;

public enum WatchSessionState
{
    Idle,
    Watching,
    Paused,
    Setup,
}

public sealed class WatchSession
{
    public WatchSessionState State { get; set; } = WatchSessionState.Idle;
    public HashSet<string> MonitorIds { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string? SetupMonitorId { get; set; }

    public bool IsWatching => State == WatchSessionState.Watching || State == WatchSessionState.Setup;
}