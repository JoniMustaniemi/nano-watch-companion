using System.Text.Json;
using System.Text.Json.Nodes;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;

namespace NanoWatch.Infrastructure.Storage;

public sealed class RuleBootstrap
{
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

    /// <summary>Removes Outlook visual new-mail (badge OCR) rules from rules.json.</summary>
    public int RemoveOutlookVisualMailRules()
    {
        AppPaths.EnsureDataRoot();
        if (!File.Exists(AppPaths.RulesPath))
        {
            return 0;
        }

        var text = File.ReadAllText(AppPaths.RulesPath);
        if (!text.Contains("OutlookVisualNewMail", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (JsonNode.Parse(text) is not JsonArray array)
        {
            return 0;
        }

        var kept = new JsonArray();
        var removed = 0;
        foreach (var node in array)
        {
            if (node is JsonObject obj
                && string.Equals(
                    obj["ConditionType"]?.GetValue<string>(),
                    "OutlookVisualNewMail",
                    StringComparison.OrdinalIgnoreCase))
            {
                removed++;
                continue;
            }

            kept.Add(node?.DeepClone());
        }

        if (removed == 0)
        {
            return 0;
        }

        File.WriteAllText(
            AppPaths.RulesPath,
            kept.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return removed;
    }

    /// <summary>Moves legacy full-screen region rules to the default inset crop.</summary>
    public int UpgradeFullScreenRegionRulesToInset()
    {
        var inset = NormalizedRect.ScreenCaptureInset;
        var legacyInset = new NormalizedRect(0.06, 0.04, 0.88, 0.90);
        var olderInset = new NormalizedRect(0.018, 0.014, 0.964, 0.968);
        var rules = _ruleStore.Load().ToList();
        var changed = 0;
        foreach (var rule in rules)
        {
            if (rule.ConditionType != WatchConditionType.RegionChanged)
            {
                continue;
            }

            if (!IsFullScreen(rule.Region))
            {
                continue;
            }

            rule.Region = inset;
            rule.RegionScreenFallback = inset;
            changed++;
        }

        foreach (var rule in rules)
        {
            if (rule.ConditionType != WatchConditionType.RegionChanged)
            {
                continue;
            }

            if (!RegionsEqual(rule.Region, legacyInset)
                && !RegionsEqual(rule.RegionScreenFallback, legacyInset)
                && !RegionsEqual(rule.Region, olderInset)
                && !RegionsEqual(rule.RegionScreenFallback, olderInset))
            {
                continue;
            }

            rule.Region = inset;
            rule.RegionScreenFallback = inset;
            changed++;
        }

        if (changed == 0)
        {
            return 0;
        }

        _ruleStore.Save(rules);
        return changed;
    }

    private static bool RegionsEqual(NormalizedRect a, NormalizedRect b) =>
        Math.Abs(a.X - b.X) < 0.002
        && Math.Abs(a.Y - b.Y) < 0.002
        && Math.Abs(a.Width - b.Width) < 0.002
        && Math.Abs(a.Height - b.Height) < 0.002;

    private static bool IsFullScreen(NormalizedRect r) =>
        Math.Abs(r.X) < 0.001
        && Math.Abs(r.Y) < 0.001
        && Math.Abs(r.Width - 1) < 0.001
        && Math.Abs(r.Height - 1) < 0.001;
}