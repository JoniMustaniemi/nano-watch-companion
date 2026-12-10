namespace NanoWatch.Core.Models;

public sealed class WatchRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Watch";
    public bool Enabled { get; set; } = true;
    public string MonitorId { get; set; } = "";
    public NormalizedRect Region { get; set; } = NormalizedRect.Full;
    public WatchConditionType ConditionType { get; set; } = WatchConditionType.RegionChanged;
    public string TextPattern { get; set; } = "";
    public bool CaseSensitive { get; set; }
    public double ChangeSensitivity { get; set; } = 12.0;
    public int CooldownSeconds { get; set; } = 300;
    public bool NotifyNano { get; set; } = true;
    public bool LocalToast { get; set; } = true;
}
