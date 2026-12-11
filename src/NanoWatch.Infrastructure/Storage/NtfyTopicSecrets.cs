using System.Text.Json;
using NanoWatch.Domain.Models;

namespace NanoWatch.Infrastructure.Storage;

public static class NtfyTopicSecrets
{
    public static void HydrateConfigTopic(AppConfig config, string json)
    {
        config.MatchNtfyTopic = SecretProtector.Unprotect(config.MatchNtfyTopicProtected);
        if (!string.IsNullOrEmpty(config.MatchNtfyTopic))
        {
            return;
        }

        if (TryReadLegacyPlainString(json, "MatchNtfyTopic", out var legacy))
        {
            config.MatchNtfyTopic = legacy;
        }
    }

    public static void ApplyConfigTopicForSave(AppConfig config)
    {
        config.MatchNtfyTopicProtected = string.IsNullOrEmpty(config.MatchNtfyTopic)
            ? null
            : SecretProtector.Protect(config.MatchNtfyTopic);
    }

    public static void HydrateRuleTopic(WatchRule rule, JsonElement? legacyRuleNode)
    {
        rule.NtfyTopic = SecretProtector.Unprotect(rule.NtfyTopicProtected);
        rule.NtfyTopicProtected = null;
        if (!string.IsNullOrEmpty(rule.NtfyTopic))
        {
            return;
        }

        if (legacyRuleNode is { } node
            && node.TryGetProperty("NtfyTopic", out var prop)
            && prop.ValueKind == JsonValueKind.String)
        {
            var legacy = prop.GetString();
            if (!string.IsNullOrWhiteSpace(legacy))
            {
                rule.NtfyTopic = legacy.Trim();
            }
        }
    }

    public static WatchRule ForRuleSave(WatchRule rule)
    {
        var copy = rule.Clone();
        copy.NtfyTopicProtected = SecretProtector.Protect(rule.NtfyTopic);
        copy.NtfyTopic = null;
        return copy;
    }

    private static bool TryReadLegacyPlainString(string json, string propertyName, out string? value)
    {
        value = null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty(propertyName, out var prop)
                && prop.ValueKind == JsonValueKind.String)
            {
                value = prop.GetString();
                return !string.IsNullOrWhiteSpace(value);
            }
        }
        catch (JsonException)
        {
        }

        return false;
    }
}