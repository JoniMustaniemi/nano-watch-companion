using NanoWatch.Domain.Abstractions;

namespace NanoWatch.App.Services;

/// <summary>
/// Overlay HWNDs use WDA_EXCLUDEFROMCAPTURE — no per-poll hide/show (avoids visible blink).
/// </summary>
public sealed class WpfCaptureOverlaySuppression : ICaptureOverlaySuppression
{
    public IDisposable SuppressChromeForMonitor(string monitorId) => NoopDisposable.Instance;

    private sealed class NoopDisposable : IDisposable
    {
        public static readonly NoopDisposable Instance = new();
        public void Dispose() { }
    }
}