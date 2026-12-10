namespace NanoWatch.Domain.Models;

public enum WatchConditionType
{
    RegionChanged,
    TextContains,
    ForegroundTitleContains,

    /// <summary>Mail list pixels changed and unread badge digits increased (visual only).</summary>
    OutlookVisualNewMail,
}