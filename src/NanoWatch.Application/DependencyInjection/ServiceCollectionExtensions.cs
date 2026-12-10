using Microsoft.Extensions.DependencyInjection;
using NanoWatch.Application.Engine;
using NanoWatch.Application.Nano;
using NanoWatch.Application.Session;
using NanoWatch.Domain.Abstractions;

namespace NanoWatch.Application.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNanoWatchApplication(this IServiceCollection services)
    {
        services.AddSingleton<WatchSession>();
        services.AddSingleton<WatchEngine>();
        services.AddSingleton<IWatchEventPublisher, WatchEventPublisher>();
        services.AddSingleton<IWatchConditionEvaluator, RegionChangedEvaluator>();
        services.AddSingleton<IWatchConditionEvaluator, TextContainsEvaluator>();
        services.AddSingleton<IWatchConditionEvaluator, ForegroundTitleEvaluator>();
        services.AddSingleton<IWatchConditionEvaluator, OutlookVisualNewMailEvaluator>();
        return services;
    }
}