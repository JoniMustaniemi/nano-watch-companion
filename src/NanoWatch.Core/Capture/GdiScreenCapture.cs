using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NanoWatch.Core.Monitors;

namespace NanoWatch.Core.Capture;

public sealed class GdiScreenCapture : IScreenCapture
{
    public byte[] CaptureRegion(MonitorInfo monitor, int x, int y, int width, int height)
    {
        using var bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(monitor.X + x, monitor.Y + y, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}
