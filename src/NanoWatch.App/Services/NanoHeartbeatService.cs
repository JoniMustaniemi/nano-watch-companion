using Microsoft.Extensions.Hosting;
using NanoWatch.Application.Nano;
using NanoWatch.Application.Session;
using NanoWatch.Domain.Abstractions;
using NanoWatch.App.Hosting;

namespace NanoWatch.App.Services;

public sealed class NanoHeartbeatService : BackgroundService
{
    private readonly INanoApiClient _api;
    private readonly IMonitorProvider _monitors;
    private readonly WatchSession _session;
    private readonly WatchAppState _appState;

    public NanoHeartbeatService(
        INanoApiClient api,
        IMonitorProvider monitors,
        WatchSession session,
        WatchAppState appState)
    {
        _api = api;
        _monitors = monitors;
        _session = session;
        _appState = appState;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var config = _appState.Config;
            var intervalSeconds = Math.Max(15, config.HeartbeatIntervalSeconds);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (!NanoNetworkingPolicy.IsEnabled(config)
                || config.Paused
                || _session.MonitorIds.Count == 0)
            {
                continue;
            }

            var monitors = _monitors.List()
                .Select(m => new
                {
                    Id = m.Id,
                    Name = m.DisplayName,
                    Watching = _session.MonitorIds.Contains(m.Id),
                })
                .ToList();

            _ = await _api.PostHeartbeatAsync(
                config,
                new
                {
                    DeviceId = config.DeviceId,
                    DeviceName = config.DeviceName,
                    Version = "0.1.0",
                    Monitors = monitors,
                    At = DateTimeOffset.UtcNow.ToString("O"),
                },
                stoppingToken).ConfigureAwait(false);
        }
    }
}