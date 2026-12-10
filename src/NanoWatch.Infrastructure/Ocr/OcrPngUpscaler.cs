using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace NanoWatch.Infrastructure.Ocr;

/// <summary>WinRT OCR misses tiny badge crops; upscale before recognition.</summary>
internal static class OcrPngUpscaler
{
    private const int MinWidth = 168;
    private const int MinHeight = 52;
    private const double MaxScale = 4.0;

    public static byte[] UpscaleIfSmall(byte[] pngBytes)
    {
        if (pngBytes.Length == 0)
        {
            return pngBytes;
        }

        try
        {
            using var input = new MemoryStream(pngBytes);
            using var source = new Bitmap(input);
            var scale = Math.Max(MinWidth / (double)source.Width, MinHeight / (double)source.Height);
            if (scale <= 1.05)
            {
                return pngBytes;
            }

            scale = Math.Min(scale, MaxScale);
            var width = Math.Max(1, (int)Math.Round(source.Width * scale));
            var height = Math.Max(1, (int)Math.Round(source.Height * scale));
            using var scaled = new Bitmap(width, height, PixelFormat.Format24bppRgb);
            using (var graphics = Graphics.FromImage(scaled))
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.DrawImage(source, 0, 0, width, height);
            }

            using var output = new MemoryStream();
            scaled.Save(output, ImageFormat.Png);
            return output.ToArray();
        }
        catch
        {
            return pngBytes;
        }
    }
}