using NanoWatch.Domain.Monitors;

namespace NanoWatch.Domain.Abstractions;

public interface IScreenCapture
{
    byte[] CaptureRegion(MonitorInfo monitor, int x, int y, int width, int height);
}