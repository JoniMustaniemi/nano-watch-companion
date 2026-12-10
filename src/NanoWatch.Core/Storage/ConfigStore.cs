using System.Text.Json;

namespace NanoWatch.Core.Storage;

public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public AppConfig Load()
    {
        AppPaths.EnsureDataRoot();
        if (!File.Exists(AppPaths.ConfigPath))
        {
            var created = new AppConfig();
            Save(created);
            return created;
        }

        var json = File.ReadAllText(AppPaths.ConfigPath);
        var config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
        config.NanoApiKey = SecretProtector.Unprotect(config.NanoApiKeyProtected);
        return config;
    }

    public void Save(AppConfig config)
    {
        AppPaths.EnsureDataRoot();
        config.NanoApiKeyProtected = SecretProtector.Protect(config.NanoApiKey);
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(AppPaths.ConfigPath, json);
    }
}