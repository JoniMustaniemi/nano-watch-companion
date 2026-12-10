using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NanoWatch.App.Diagnostics;
using NanoWatch.App.Hosting;
using NanoWatch.App.Services;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Application.DependencyInjection;
using NanoWatch.Infrastructure.DependencyInjection;
using NanoWatch.Overlay;

namespace NanoWatch.App.Composition;

public static class AppServiceCollectionExtensions
{
    public static IServiceCollection AddNanoWatchApp(this IServiceCollection services)
    {
        services.AddSingleton<WatchAppState>();
        services.AddSingleton<IWatchDiagnostics, DebugWatchDiagnostics>();
        services.AddSingleton<OverlayManager>();
        services.AddSingleton<ICaptureOverlaySuppression, WpfCaptureOverlaySuppression>();
        services.AddSingleton<CaptureRegionDebugMapper>();
        services.AddSingleton<TrayApplicationCoordinator>();
        services.AddSingleton<MatchNotificationHandler>();
        services.AddHostedService<NanoHeartbeatService>();

        services.AddNanoWatchApplication();
        services.AddNanoWatchInfrastructure();

        return services;
    }

    public static IHost BuildNanoWatchHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddNanoWatchApp();
        return builder.Build();
    }
}