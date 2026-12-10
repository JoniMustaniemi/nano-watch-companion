using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Nano;

public static class NanoNetworkingPolicy
{
    public static bool IsEnabled(AppConfig config) =>
        !config.LocalOnlyMode && !string.IsNullOrWhiteSpace(config.NanoApiBase);
}