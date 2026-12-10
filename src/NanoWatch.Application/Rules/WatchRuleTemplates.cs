using NanoWatch.Application.Regions;
using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Rules;

public enum WatchRuleTemplateId
{
    ScreenRegionChange,
    OutlookEmptyInbox,
    WebsiteTextInBar,
    ForegroundTitle,
}

public static class WatchRuleTemplates
{
    /// <summary>Templates offered in the rules UI (others remain for existing saved rules).</summary>
    public static IReadOnlyList<WatchRuleTemplateId> AddableTemplateIds { get; } =
    [
        WatchRuleTemplateId.OutlookEmptyInbox,
        WatchRuleTemplateId.ScreenRegionChange,
    ];

    /// <summary>Outlook empty-unread message (center-right of reading pane).</summary>
    public static readonly NormalizedRect OutlookEmptyInboxCenter = new(0.46, 0.496, 0.40, 0.24);

    /// <summary>Default monitor crop — inside Nano animated border.</summary>
    public static readonly NormalizedRect ScreenCaptureInset = NormalizedRect.ScreenCaptureInset;

    public static WatchRule Create(WatchRuleTemplateId templateId, string monitorId)
    {
        return templateId switch
        {
            WatchRuleTemplateId.OutlookEmptyInbox => new WatchRule
            {
                Name = OutlookWatchLabels.NewMailAlert,
                MonitorId = monitorId,
                Region = OutlookEmptyInboxCenter,
                RegionScreenFallback = OutlookEmptyInboxCenter,
                ConditionType = WatchConditionType.OutlookEmptyInboxCleared,
                TextPattern = "Ei lukemattomia viestejä|No unread messages",
                CooldownSeconds = 45,
                LocalToast = true,
                NotifyNano = false,
                CaptureWindowTitleContains = "Outlook|Postilaatikko|Posti|Saapuneet|Inbox|mail",
            },
            WatchRuleTemplateId.WebsiteTextInBar => new WatchRule
            {
                Name = "Website text in bar",
                MonitorId = monitorId,
                Region = new NormalizedRect(0, 0, 1, 0.14),
                ConditionType = WatchConditionType.TextContains,
                TextPattern = "example.com",
                CooldownSeconds = 60,
                LocalToast = true,
                NotifyNano = false,
            },
            WatchRuleTemplateId.ForegroundTitle => new WatchRule
            {
                Name = "Window title contains",
                MonitorId = monitorId,
                Region = NormalizedRect.Full,
                ConditionType = WatchConditionType.ForegroundTitleContains,
                TextPattern = "Outlook",
                CooldownSeconds = 45,
                LocalToast = true,
                NotifyNano = false,
            },
            WatchRuleTemplateId.ScreenRegionChange => new WatchRule
            {
                Name = "Screen region change",
                MonitorId = monitorId,
                Region = ScreenCaptureInset,
                RegionScreenFallback = ScreenCaptureInset,
                ConditionType = WatchConditionType.RegionChanged,
                ChangeSensitivity = 14,
                CooldownSeconds = 60,
                LocalToast = false,
                NotifyNano = false,
            },
            _ => throw new ArgumentOutOfRangeException(nameof(templateId)),
        };
    }

    public static string Describe(WatchRuleTemplateId templateId) => templateId switch
    {
        WatchRuleTemplateId.OutlookEmptyInbox =>
            "OCR on the center of Outlook (unread filter). Arms when “Ei lukemattomia viestejä” is visible; alerts when that message disappears.",
        WatchRuleTemplateId.WebsiteTextInBar =>
            "OCR on the top strip of the display. Match when text contains your pattern (use | for alternatives).",
        WatchRuleTemplateId.ForegroundTitle =>
            "When the focused window on this display has matching text in its title bar.",
        WatchRuleTemplateId.ScreenRegionChange =>
            "Fires when pixels in the capture region change enough (video/animations can retrigger).",
        _ => "",
    };
}