using NanoWatch.Core.Models;

namespace NanoWatch.Core.Storage;

public static class RuleBootstrap
{
    public static bool EnsureStarterRules(IEnumerable<string> activeMonitorIds)
    {
        AppPaths.EnsureDataRoot();
        if (File.Exists(AppPaths.RulesPath))
        {
            return false;
        }

        var monitorId = activeMonitorIds.FirstOrDefault() ?? "";
        var rules = new List<WatchRule>
        {
            new()
            {
                Name = "Screen change (full display)",
                MonitorId = monitorId,
                Region = NormalizedRect.Full,
                ConditionType = WatchConditionType.RegionChanged,
                ChangeSensitivity = 14,
                CooldownSeconds = 20,
            },
        };

        new RuleStore().Save(rules);
        return true;
    }
}