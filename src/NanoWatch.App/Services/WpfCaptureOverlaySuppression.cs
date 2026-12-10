using System.Windows;
using System.Windows.Threading;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Overlay;
namespace NanoWatch.App.Services;

public sealed class WpfCaptureOverlaySuppression : ICaptureOverlaySuppression
{
    private readonly OverlayManager _overlay;

    public WpfCaptureOverlaySuppression(OverlayManager overlay)
    {
        _overlay = overlay;
    }

    public IDisposable SuppressChromeForMonitor(string monitorId)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher
            ?? throw new InvalidOperationException("WPF dispatcher not available.");

        if (dispatcher.CheckAccess())
        {
            _overlay.SetLabelSuppressed(monitorId, suppressed: true);
            return new Restore(() => _overlay.SetLabelSuppressed(monitorId, suppressed: false));
        }

        dispatcher.Invoke(() => _overlay.SetLabelSuppressed(monitorId, suppressed: true));
        return new Restore(() => dispatcher.Invoke(() => _overlay.SetLabelSuppressed(monitorId, suppressed: false)));
    }

    private sealed class Restore : IDisposable
    {
        private readonly Action _restore;

        public Restore(Action restore) => _restore = restore;

        public void Dispose() => _restore();
    }
}