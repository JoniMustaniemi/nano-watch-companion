using System.Text.Json;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Serialization;

namespace NanoWatch.Infrastructure.Storage;

public sealed class RuleStore : IRuleStore
{
    public IReadOnlyList<WatchRule> Load()
    {
        AppPaths.EnsureDataRoot();
        if (!File.Exists(AppPaths.RulesPath))
        {
            return Array.Empty<WatchRule>();
        }

        var json = File.ReadAllText(AppPaths.RulesPath);
        return JsonSerializer.Deserialize<List<WatchRule>>(json, NanoJsonOptions.Storage) ?? new List<WatchRule>();
    }

    public void Save(IEnumerable<WatchRule> rules)
    {
        AppPaths.EnsureDataRoot();
        var json = JsonSerializer.Serialize(rules.ToList(), NanoJsonOptions.Storage);
        File.WriteAllText(AppPaths.RulesPath, json);
    }
}