using System.Text.Json;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Serialization;

namespace NanoWatch.Infrastructure.Storage;

public sealed class ConfigStore : IConfigStore
{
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
        var config = JsonSerializer.Deserialize<AppConfig>(json, NanoJsonOptions.Storage) ?? new AppConfig();
        if (!json.Contains("ShowCaptureRegionOverlay", StringComparison.OrdinalIgnoreCase))
        {
            config.ShowCaptureRegionOverlay = true;
        }

        ConfigProtectedFields.Hydrate(config, json);
        return config;
    }

    public void Save(AppConfig config)
    {
        AppPaths.EnsureDataRoot();
        ConfigProtectedFields.PrepareForSave(config);
        var json = JsonSerializer.Serialize(config, NanoJsonOptions.Storage);
        File.WriteAllText(AppPaths.ConfigPath, json);
    }
}