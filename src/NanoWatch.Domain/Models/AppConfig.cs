namespace NanoWatch.Domain.Models;

public sealed class AppConfig
{
    public string DeviceId { get; set; } = Guid.NewGuid().ToString("N");
    public string DeviceName { get; set; } = Environment.MachineName;
    public string? NanoApiBase { get; set; }
    public string? NanoApiKeyProtected { get; set; }
    public bool SendThumbnailOnMatch { get; set; }
    public int HeartbeatIntervalSeconds { get; set; } = 60;
    public bool ShowNanoLabelOnBorder { get; set; } = true;

    /// <summary>Draw rule capture rectangles on the watching border (debug).</summary>
    public bool ShowCaptureRegionOverlay { get; set; } = true;
    public List<string> ActiveMonitorIds { get; set; } = new();
    public bool Paused { get; set; }
    public bool FirstRunCompleted { get; set; }

    /// <summary>When true, no HTTP calls to Nano Core (first-run / lab testing).</summary>
    public bool LocalOnlyMode { get; set; } = true;

    public bool ShowDebugPanel { get; set; } = true;

    /// <summary>Log every rule poll in the debug panel (noisy; off by default).</summary>
    public bool VerboseDebugLog { get; set; }

    /// <summary>Tray balloon when a rule fires (off by default — use debug log while testing).</summary>
    public bool ShowMatchToasts { get; set; }

    /// <summary>SMTP host for rule match emails (Gmail: smtp.gmail.com).</summary>
    public string? MatchEmailSmtpHost { get; set; } = "smtp.gmail.com";

    public int MatchEmailSmtpPort { get; set; } = 587;

    /// <summary>Gmail address used to send alerts (usually your Google account).</summary>
    public string? MatchEmailFrom { get; set; }

    public string? MatchEmailPasswordProtected { get; set; }

    /// <summary>Used when a rule has email notify on but no per-rule address.</summary>
    public string? MatchEmailDefaultTo { get; set; }

    /// <summary>ntfy server base URL (e.g. https://ntfy.sh).</summary>
    public string? MatchNtfyServerUrl { get; set; } = "https://ntfy.sh";

    /// <summary>DPAPI-protected default ntfy topic (not plain text on disk).</summary>
    public string? MatchNtfyTopicProtected { get; set; }

    /// <summary>ntfy priority header: min, low, default, high, urgent, max.</summary>
    public string? MatchNtfyPriority { get; set; } = "high";

    public string? MatchNtfyTokenProtected { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? NanoApiKey { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? MatchEmailPassword { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? MatchNtfyToken { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? MatchNtfyTopic { get; set; }

    /// <summary>When true, next save clears the stored ntfy access token.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool ClearMatchNtfyToken { get; set; }
}