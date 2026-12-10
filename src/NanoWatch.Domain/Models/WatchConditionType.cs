namespace NanoWatch.Domain.Models;

public enum WatchConditionType
{
    RegionChanged,
    TextContains,
    ForegroundTitleContains,

    /// <summary>OCR: alert when the empty-inbox phrase disappears (Outlook unread filter view).</summary>
    OutlookEmptyInboxCleared,
}