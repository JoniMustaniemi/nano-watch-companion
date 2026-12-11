using System.Text.Json;
using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Serialization;

namespace NanoWatch.Infrastructure.Storage;

internal static class ConfigProtectedFields
{
    public static void Hydrate(AppConfig config, string json)
    {
        config.NanoApiKey = SecretProtector.Unprotect(config.NanoApiKeyProtected);
        config.MatchEmailPassword = SecretProtector.Unprotect(config.MatchEmailPasswordProtected);
        config.MatchNtfyToken = SecretProtector.Unprotect(config.MatchNtfyTokenProtected);
        NtfyTopicSecrets.HydrateConfigTopic(config, json);
    }

    public static void PrepareForSave(AppConfig config)
    {
        config.NanoApiKeyProtected = SecretProtector.Protect(config.NanoApiKey);

        var existing = TryReadExisting();
        ApplyEmailPasswordForSave(config, existing);
        ApplyNtfyTokenForSave(config, existing);
        NtfyTopicSecrets.ApplyConfigTopicForSave(config);
    }

    private static AppConfig? TryReadExisting()
    {
        if (!File.Exists(AppPaths.ConfigPath))
        {
            return null;
        }

        return JsonSerializer.Deserialize<AppConfig>(
            File.ReadAllText(AppPaths.ConfigPath),
            NanoJsonOptions.Storage);
    }

    private static void ApplyEmailPasswordForSave(AppConfig config, AppConfig? existing)
    {
        if (!string.IsNullOrEmpty(config.MatchEmailPassword))
        {
            config.MatchEmailPasswordProtected = SecretProtector.Protect(config.MatchEmailPassword);
            return;
        }

        if (string.IsNullOrEmpty(config.MatchEmailPasswordProtected) && existing is not null)
        {
            config.MatchEmailPasswordProtected = existing.MatchEmailPasswordProtected;
        }
    }

    private static void ApplyNtfyTokenForSave(AppConfig config, AppConfig? existing)
    {
        if (config.ClearMatchNtfyToken)
        {
            config.MatchNtfyToken = null;
            config.MatchNtfyTokenProtected = null;
            config.ClearMatchNtfyToken = false;
            return;
        }

        if (!string.IsNullOrEmpty(config.MatchNtfyToken))
        {
            config.MatchNtfyTokenProtected = SecretProtector.Protect(config.MatchNtfyToken);
            return;
        }

        if (string.IsNullOrEmpty(config.MatchNtfyTokenProtected) && existing is not null)
        {
            config.MatchNtfyTokenProtected = existing.MatchNtfyTokenProtected;
        }
    }
}