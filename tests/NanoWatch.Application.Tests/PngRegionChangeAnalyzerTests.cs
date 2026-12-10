using System.Drawing;
using System.Drawing.Imaging;
using NanoWatch.Infrastructure.Imaging;
using Xunit;

namespace NanoWatch.Application.Tests;

public class PngRegionChangeAnalyzerTests
{
    [Fact]
    public void Detects_large_region_change_at_template_sensitivity()
    {
        var analyzer = new PngRegionChangeAnalyzer();
        var previous = EncodePng(400, 300, fill: Color.Black);
        using var bmp = new Bitmap(400, 300);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
            g.FillRectangle(Brushes.White, 80, 40, 240, 200);
        }

        var current = EncodePng(bmp);
        Assert.True(analyzer.HasMeaningfulChange(previous, current, sensitivity: 14));
    }

    private static byte[] EncodePng(int w, int h, Color fill)
    {
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(fill);
        }

        return EncodePng(bmp);
    }

    private static byte[] EncodePng(Bitmap bmp)
    {
        using var stream = new MemoryStream();
        bmp.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}