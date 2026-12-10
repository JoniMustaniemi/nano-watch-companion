using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Application.Rules;

public static class WatchMonitoringSummary
{
    public static IReadOnlyList<MonitoringLabelItem> BuildLabelItems(
        IReadOnlyList<MonitorInfo> watchedMonitors,
        IEnumerable<WatchRule> rules,
        IMonitorProvider monitors)
    {
        if (watchedMonitors.Count == 0)
        {
            return Array.Empty<MonitoringLabelItem>();
        }

        var items = new List<MonitoringLabelItem>();
        foreach (var rule in rules.Where(static r => r.Enabled))
        {
            var onMonitor = watchedMonitors.FirstOrDefault(m => RuleAppliesToMonitor(rule, m, watchedMonitors, monitors));
            if (onMonitor is null)
            {
                continue;
            }

            var label = OutlookWatchLabels.DisplayName(rule);
            if (string.IsNullOrEmpty(label))
            {
                label = RuleConditionLabel(rule.ConditionType);
            }

            if (watchedMonitors.Count > 1)
            {
                label = $"{ShortMonitorName(onMonitor)} · {label}";
            }

            items.Add(new MonitoringLabelItem(rule.Id, label));
        }

        return items;
    }

    public static string Format(
        IReadOnlyList<MonitorInfo> watchedMonitors,
        IEnumerable<WatchRule> rules,
        IMonitorProvider monitors)
    {
        var items = BuildLabelItems(watchedMonitors, rules, monitors);
        return items.Count == 0
            ? "No active rules"
            : string.Join("  ·  ", items.Select(static i => i.Label));
    }

    private static string RuleConditionLabel(WatchConditionType type) => type switch
    {
        WatchConditionType.RegionChanged => "Region change",
        WatchConditionType.TextContains => "Text in region",
        WatchConditionType.ForegroundTitleContains => "Window title",
        WatchConditionType.OutlookEmptyInboxCleared => OutlookWatchLabels.NewMailAlert,
        _ => "Watch",
    };

    private static string ShortMonitorName(MonitorInfo monitor)
    {
        var name = monitor.DisplayName.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return "Display";
        }

        var paren = name.IndexOf('(');
        if (paren > 0)
        {
            name = name[..paren].Trim();
        }

        return name.Length > 14 ? name[..14].TrimEnd() + "…" : name;
    }

    internal static bool RuleAppliesToMonitor(
        WatchRule rule,
        MonitorInfo watched,
        IReadOnlyList<MonitorInfo> watchedMonitors,
        IMonitorProvider monitors)
    {
        if (string.Equals(rule.MonitorId, watched.Id, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (monitors.FindById(rule.MonitorId) is not null)
        {
            return false;
        }

        return watchedMonitors.Count > 0
            && string.Equals(watchedMonitors[0].Id, watched.Id, StringComparison.OrdinalIgnoreCase);
    }
}