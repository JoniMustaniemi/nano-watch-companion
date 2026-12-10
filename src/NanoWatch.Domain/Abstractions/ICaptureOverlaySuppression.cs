namespace NanoWatch.Domain.Abstractions;

/// <summary>Hides on-screen Nano chrome briefly so screen capture reflects apps under the overlay.</summary>
public interface ICaptureOverlaySuppression
{
    IDisposable SuppressChromeForMonitor(string monitorId);
}