namespace NanoWatch.Domain.Models;

public sealed class WatchRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Watch";
    public bool Enabled { get; set; } = true;
    public string MonitorId { get; set; } = "";
    public NormalizedRect Region { get; set; } = NormalizedRect.ScreenCaptureInset;
    public WatchConditionType ConditionType { get; set; } = WatchConditionType.RegionChanged;
    public string TextPattern { get; set; } = "";
    public bool CaseSensitive { get; set; }
    public double ChangeSensitivity { get; set; } = 12.0;
    public int CooldownSeconds { get; set; } = 300;
    public bool NotifyNano { get; set; } = true;
    public bool LocalToast { get; set; } = true;

    /// <summary>Send an SMTP email when this rule matches (requires Gmail/SMTP in Nano settings).</summary>
    public bool EmailNotify { get; set; }

    /// <summary>Recipient; when empty, uses <see cref="AppConfig.MatchEmailDefaultTo"/>.</summary>
    public string? EmailNotifyTo { get; set; }

    /// <summary>
    /// When set, capture reads this window on the monitor (not only when focused). Region is relative to the window bounds.
    /// </summary>
    public string? CaptureWindowTitleContains { get; set; }

    /// <summary>
    /// OCR gate before alerting: text must appear in <see cref="ReportOnlyIfRegion"/> (window-relative when window capture is set).
    /// </summary>
    public string? ReportOnlyIfTextPattern { get; set; }

    public NormalizedRect ReportOnlyIfRegion { get; set; } = new(0, 0, 0, 0);

    /// <summary>OCR gate region on the monitor when window capture falls back to on-screen pixels.</summary>
    public NormalizedRect ReportOnlyIfScreenRegion { get; set; } = new(0, 0, 0, 0);

    /// <summary>Capture region on the monitor when window capture falls back to on-screen pixels.</summary>
    public NormalizedRect RegionScreenFallback { get; set; } = new(0, 0, 0, 0);

    /// <summary>Window-relative crop of an unread count badge (OCR digits). Empty = list change only.</summary>
    public NormalizedRect DigitsRegion { get; set; } = new(0, 0, 0, 0);

    /// <summary>Monitor-relative unread badge crop when using on-screen capture.</summary>
    public NormalizedRect DigitsRegionScreenFallback { get; set; } = new(0, 0, 0, 0);
}