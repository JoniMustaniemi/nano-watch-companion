using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Rules;

public enum WatchRuleTemplateId
{
    OutlookNewMail,
    WebsiteTextInBar,
    ForegroundTitle,
    ScreenRegionChange,
}

public static class WatchRuleTemplates
{
    public static readonly NormalizedRect OutlookMailList = new(0, 0.12, 0.42, 0.88);
    public static readonly NormalizedRect OutlookSaapuneetBadge = new(0.01, 0.16, 0.13, 0.10);

    public static WatchRule Create(WatchRuleTemplateId templateId, string monitorId)
    {
        return templateId switch
        {
            WatchRuleTemplateId.OutlookNewMail => new WatchRule
            {
                Name = "Outlook — new mail in list",
                MonitorId = monitorId,
                Region = OutlookMailList,
                RegionScreenFallback = OutlookMailList,
                DigitsRegion = OutlookSaapuneetBadge,
                DigitsRegionScreenFallback = OutlookSaapuneetBadge,
                ConditionType = WatchConditionType.OutlookVisualNewMail,
                ChangeSensitivity = 9,
                CooldownSeconds = 45,
                LocalToast = true,
                NotifyNano = false,
                EmailNotify = false,
                EmailNotifyTo = "mustaniemijoni@gmail.com",
                CaptureWindowTitleContains = "Outlook|Postilaatikko|Saapuneet|Inbox",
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
                Region = NormalizedRect.Full,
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
        WatchRuleTemplateId.OutlookNewMail =>
            "Visual only: watches the mail list and the Saapuneet unread number. Alerts when the list changes and that badge goes up. Outlook on this monitor, not minimized. Focus not required.",
        WatchRuleTemplateId.WebsiteTextInBar =>
            "OCR on the top strip of the display. Match when text contains your pattern (use | for alternatives).",
        WatchRuleTemplateId.ForegroundTitle =>
            "When the focused window on this display has matching text in its title bar.",
        WatchRuleTemplateId.ScreenRegionChange =>
            "Fires when pixels in the capture region change enough (video/animations can retrigger).",
        _ => "",
    };
}