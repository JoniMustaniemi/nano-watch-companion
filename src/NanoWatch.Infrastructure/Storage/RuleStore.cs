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
        var rules = JsonSerializer.Deserialize<List<WatchRule>>(json, NanoJsonOptions.Storage) ?? new List<WatchRule>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return rules;
        }

        var array = doc.RootElement;
        for (var i = 0; i < rules.Count && i < array.GetArrayLength(); i++)
        {
            NtfyTopicSecrets.HydrateRuleTopic(rules[i], array[i]);
        }

        return rules;
    }

    public void Save(IEnumerable<WatchRule> rules)
    {
        AppPaths.EnsureDataRoot();
        var payload = rules.Select(NtfyTopicSecrets.ForRuleSave).ToList();
        var json = JsonSerializer.Serialize(payload, NanoJsonOptions.Storage);
        File.WriteAllText(AppPaths.RulesPath, json);
    }
}