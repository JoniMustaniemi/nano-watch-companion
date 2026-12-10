using System.Text.Json;
using NanoWatch.Core.Models;

namespace NanoWatch.Core.Storage;

public sealed class RuleStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public IReadOnlyList<WatchRule> Load()
    {
        AppPaths.EnsureDataRoot();
        if (!File.Exists(AppPaths.RulesPath))
        {
            return Array.Empty<WatchRule>();
        }

        var json = File.ReadAllText(AppPaths.RulesPath);
        return JsonSerializer.Deserialize<List<WatchRule>>(json, JsonOptions) ?? new List<WatchRule>();
    }

    public void Save(IEnumerable<WatchRule> rules)
    {
        AppPaths.EnsureDataRoot();
        var json = JsonSerializer.Serialize(rules.ToList(), JsonOptions);
        File.WriteAllText(AppPaths.RulesPath, json);
    }
}
