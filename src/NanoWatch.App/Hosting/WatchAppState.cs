using NanoWatch.Domain.Models;

namespace NanoWatch.App.Hosting;

public sealed class WatchAppState
{
    public AppConfig Config { get; set; } = new();
}