using NanoWatch.Core.Monitors;

namespace NanoWatch.Core.Capture;

public interface IScreenCapture
{
    byte[] CaptureRegion(MonitorInfo monitor, int x, int y, int width, int height);
}
