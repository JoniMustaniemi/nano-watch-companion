namespace NanoWatch.Core.Storage;

public sealed class AppConfig
{
    public string DeviceId { get; set; } = Guid.NewGuid().ToString("N");
    public string DeviceName { get; set; } = Environment.MachineName;
    public string? NanoApiBase { get; set; }
    public string? NanoApiKeyProtected { get; set; }
    public bool SendThumbnailOnMatch { get; set; }
    public int HeartbeatIntervalSeconds { get; set; } = 60;
    public bool ShowNanoLabelOnBorder { get; set; } = true;
    public List<string> ActiveMonitorIds { get; set; } = new();
    public bool Paused { get; set; }
    public bool FirstRunCompleted { get; set; }

    /// <summary>When true, no HTTP calls to Nano Core (first-run / lab testing).</summary>
    public bool LocalOnlyMode { get; set; } = true;

    public bool ShowDebugPanel { get; set; } = true;

    [System.Text.Json.Serialization.JsonIgnore]
    public string? NanoApiKey { get; set; }
}