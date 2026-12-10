using NanoWatch.Domain.Monitors;

namespace NanoWatch.Domain.Abstractions;

public interface IMonitorProvider
{
    IReadOnlyList<MonitorInfo> List();
    MonitorInfo? FindById(string monitorId);
}