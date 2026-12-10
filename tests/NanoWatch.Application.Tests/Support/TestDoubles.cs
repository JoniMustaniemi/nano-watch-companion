using NanoWatch.Application.Engine;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;
using NanoWatch.Domain.Nano;

namespace NanoWatch.Application.Tests.Support;

internal sealed class FakeRegionChangeAnalyzer : IRegionChangeAnalyzer
{
    public bool HasMeaningfulChange(ReadOnlySpan<byte> previousPng, ReadOnlySpan<byte> currentPng, double sensitivity) =>
        !previousPng.SequenceEqual(currentPng)
        && RegionChangeDetector.HasChanged(previousPng, currentPng, sensitivity);
}

internal sealed class FakeWindowRegionCapture : IWindowRegionCapture
{
    public bool TryCapture(
        MonitorInfo monitor,
        string windowTitleContains,
        NormalizedRect region,
        out byte[] pngBytes)
    {
        pngBytes = Array.Empty<byte>();
        return false;
    }

    public bool TryGetRegionOnMonitor(
        MonitorInfo monitor,
        string? windowTitleContains,
        NormalizedRect region,
        NormalizedRect screenFallback,
        out int x,
        out int y,
        out int width,
        out int height)
    {
        (x, y, width, height) = region.ToPixels(monitor.Width, monitor.Height);
        return width > 0 && height > 0;
    }
}

internal sealed class FakeScreenCapture : IScreenCapture
{
    public byte[] NextCapture { get; set; } = new byte[] { 1, 2, 3 };

    public byte[] CaptureRegion(MonitorInfo monitor, int x, int y, int width, int height) =>
        NextCapture.ToArray();
}

internal sealed class FakeRuleStore : IRuleStore
{
    public IReadOnlyList<WatchRule> Rules { get; set; } = new List<WatchRule>();

    public IReadOnlyList<WatchRule> Load() => Rules;

    public void Save(IEnumerable<WatchRule> rules) => Rules = rules.ToList();
}

internal sealed class FakeMonitorProvider : IMonitorProvider
{
    public IReadOnlyList<MonitorInfo> Monitors { get; set; } = new List<MonitorInfo>();

    public IReadOnlyList<MonitorInfo> List() => Monitors;

    public MonitorInfo? FindById(string monitorId) =>
        Monitors.FirstOrDefault(m => m.Id == monitorId);
}

internal sealed class FakeDiagnostics : IWatchDiagnostics
{
    public event Action? Changed;

    public int MaxLines { get; set; }

    public bool VerboseRuleEvaluations { get; set; }

    public List<string> LogLines { get; } = new();

    public void SetSessionSummary(string text)
    {
    }

    public void SetEngineSummary(string text)
    {
    }

    public void SetNanoSummary(string text)
    {
    }

    public void Log(string message)
    {
        LogLines.Add(message);
        Changed?.Invoke();
    }

    public void LogEvaluation(string ruleName, bool matched, string message) =>
        LogLines.Add($"{ruleName}:{matched}:{message}");

    public void LogMatch(string ruleName, string monitorId, string summary) =>
        LogLines.Add($"match:{ruleName}");

    public string BuildDisplayText() => string.Join('\n', LogLines);

    public void ClearLog() => LogLines.Clear();
}

internal sealed class FakeOcrService : IOcrService
{
    public string Text { get; set; } = "";

    public Task<string> RecognizePngAsync(byte[] pngBytes, CancellationToken cancellationToken = default) =>
        Task.FromResult(Text);
}

internal sealed class FakeNanoApiClient : INanoApiClient
{
    public bool PostSucceeds { get; set; } = true;
    public int PostCallCount { get; private set; }

    public Task<bool> HealthOkAsync(AppConfig config, CancellationToken cancellationToken = default) =>
        Task.FromResult(PostSucceeds);

    public Task<bool> PostWatchEventAsync(AppConfig config, WatchEventPayload payload, CancellationToken cancellationToken = default)
    {
        PostCallCount++;
        return Task.FromResult(PostSucceeds);
    }

    public Task<bool> PostHeartbeatAsync(AppConfig config, object payload, CancellationToken cancellationToken = default) =>
        Task.FromResult(PostSucceeds);

    public Task<int> ReplayQueuedEventsAsync(
        AppConfig config,
        IEventQueueStore queue,
        CancellationToken cancellationToken = default)
    {
        var pending = queue.PeekAll();
        if (!PostSucceeds)
        {
            return Task.FromResult(0);
        }

        queue.Clear();
        return Task.FromResult(pending.Count);
    }
}

internal sealed class InMemoryEventQueueStore : IEventQueueStore
{
    private readonly List<WatchEventPayload> _items = new();

    public void Enqueue(WatchEventPayload payload) => _items.Add(payload);

    public IReadOnlyList<WatchEventPayload> PeekAll() => _items.ToList();

    public void Clear() => _items.Clear();

    public int Count => _items.Count;
}