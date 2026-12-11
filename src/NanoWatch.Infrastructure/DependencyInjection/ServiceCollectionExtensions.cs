using Microsoft.Extensions.DependencyInjection;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Infrastructure.Capture;
using NanoWatch.Infrastructure.Imaging;
using NanoWatch.Infrastructure.Email;
using NanoWatch.Infrastructure.Ntfy;
using NanoWatch.Infrastructure.Monitors;
using NanoWatch.Infrastructure.Nano;
using NanoWatch.Infrastructure.Ocr;
using NanoWatch.Infrastructure.Storage;

namespace NanoWatch.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNanoWatchInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IConfigStore, ConfigStore>();
        services.AddSingleton<IRuleStore, RuleStore>();
        services.AddSingleton<IEventQueueStore, EventQueueStore>();
        services.AddSingleton<INanoApiClient, NanoApiClient>();
        services.AddSingleton<IRegionChangeAnalyzer, PngRegionChangeAnalyzer>();
        services.AddSingleton<IScreenCapture, GdiScreenCapture>();
        services.AddSingleton<IWindowRegionCapture, Win32WindowRegionCapture>();
        services.AddSingleton<IMonitorProvider, WinFormsMonitorProvider>();
        services.AddSingleton<IOcrService, WinRtOcrService>();
        services.AddSingleton<RuleBootstrap>();
        services.AddSingleton<IMatchEmailNotifier, SmtpMatchEmailNotifier>();
        services.AddSingleton<IMatchNtfyNotifier, HttpMatchNtfyNotifier>();
        return services;
    }
}