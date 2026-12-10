using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;

namespace NanoWatch.Infrastructure.Storage;

public sealed class RuleBootstrap
{
    private static readonly NormalizedRect MailList = new(0, 0.12, 0.42, 0.88);
    private static readonly NormalizedRect SaapuneetBadge = new(0.01, 0.16, 0.13, 0.10);

    private readonly IRuleStore _ruleStore;

    public RuleBootstrap(IRuleStore ruleStore)
    {
        _ruleStore = ruleStore;
    }

    /// <summary>Creates an empty rules file if missing (rules are configured in Settings).</summary>
    public bool EnsureRulesFileExists()
    {
        AppPaths.EnsureDataRoot();
        if (File.Exists(AppPaths.RulesPath))
        {
            return false;
        }

        _ruleStore.Save(Array.Empty<WatchRule>());
        return true;
    }

    /// <summary>Removes one-off legacy presets; keeps user rules.</summary>
    public int RemoveLegacyWebsitePresets()
    {
        var rules = _ruleStore.Load().ToList();
        var before = rules.Count;
        rules.RemoveAll(r =>
            r.Name.Contains("is.fi", StringComparison.OrdinalIgnoreCase)
            || (r.TextPattern?.Contains("is.fi", StringComparison.OrdinalIgnoreCase) == true
                && r.TextPattern.Contains("Ilta-Sanomat", StringComparison.OrdinalIgnoreCase))
            || r.Name.Contains("Screen change", StringComparison.OrdinalIgnoreCase));
        if (rules.Count == before)
        {
            return 0;
        }

        _ruleStore.Save(rules);
        return before - rules.Count;
    }

    /// <summary>Migrates Outlook rules to visual list + unread-badge detection (no COM, no Lukematon gate).</summary>
    public int UpgradeOutlookVisualRules()
    {
        var rules = _ruleStore.Load().ToList();
        var changed = 0;
        foreach (var rule in rules)
        {
            if (!rule.Name.Contains("Outlook", StringComparison.OrdinalIgnoreCase)
                && rule.ConditionType != WatchConditionType.OutlookVisualNewMail)
            {
                continue;
            }

            if (rule.ConditionType != WatchConditionType.OutlookVisualNewMail)
            {
                rule.ConditionType = WatchConditionType.OutlookVisualNewMail;
                rule.Name = "Outlook — new mail in list";
                changed++;
            }

            if (string.IsNullOrWhiteSpace(rule.CaptureWindowTitleContains)
                || rule.CaptureWindowTitleContains == "Outlook")
            {
                rule.CaptureWindowTitleContains = "Outlook|Postilaatikko|Saapuneet|Inbox";
                changed++;
            }

            if (rule.Region is not { Width: > 0.2, Height: > 0.5 })
            {
                rule.Region = MailList;
                changed++;
            }

            if (rule.RegionScreenFallback is not { Width: > 0, Height: > 0 })
            {
                rule.RegionScreenFallback = MailList;
                changed++;
            }

            if (rule.DigitsRegion is not { Width: > 0, Height: > 0 })
            {
                rule.DigitsRegion = SaapuneetBadge;
                changed++;
            }

            if (rule.DigitsRegionScreenFallback is not { Width: > 0, Height: > 0 })
            {
                rule.DigitsRegionScreenFallback = SaapuneetBadge;
                changed++;
            }

            if (!string.IsNullOrWhiteSpace(rule.ReportOnlyIfTextPattern)
                && (rule.ReportOnlyIfTextPattern.Contains("Lukematon", StringComparison.OrdinalIgnoreCase)
                    || rule.ReportOnlyIfTextPattern.Contains("Unread", StringComparison.OrdinalIgnoreCase)))
            {
                rule.ReportOnlyIfTextPattern = null;
                rule.ReportOnlyIfRegion = new NormalizedRect(0, 0, 0, 0);
                rule.ReportOnlyIfScreenRegion = new NormalizedRect(0, 0, 0, 0);
                changed++;
            }
        }

        if (changed == 0)
        {
            return 0;
        }

        _ruleStore.Save(rules);
        return changed;
    }
}