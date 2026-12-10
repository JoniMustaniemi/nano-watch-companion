using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NanoWatch.Domain.Abstractions;

namespace NanoWatch.Infrastructure.Imaging;

public sealed class PngRegionChangeAnalyzer : IRegionChangeAnalyzer
{
    private const double EdgeMarginFraction = 0.03;
    private const int MinChangedPixelCount = 48;

    public bool HasMeaningfulChange(ReadOnlySpan<byte> previousPng, ReadOnlySpan<byte> currentPng, double sensitivity)
    {
        if (previousPng.Length == 0 || currentPng.Length == 0)
        {
            return false;
        }

        if (previousPng.SequenceEqual(currentPng))
        {
            return false;
        }

        if (!TryLoadBitmap(previousPng, out var previous) || !TryLoadBitmap(currentPng, out var current))
        {
            return HasCompressedByteChange(previousPng, currentPng, sensitivity);
        }

        using (previous)
        using (current)
        {
            if (previous.Width != current.Width || previous.Height != current.Height)
            {
                return true;
            }

            return PixelsMeaningfullyChanged(previous, current, sensitivity);
        }
    }

    private static bool PixelsMeaningfullyChanged(Bitmap previous, Bitmap current, double sensitivity)
    {
        var w = previous.Width;
        var h = previous.Height;
        var marginX = (int)Math.Round(w * EdgeMarginFraction);
        var marginY = (int)Math.Round(h * EdgeMarginFraction);
        var x0 = marginX;
        var y0 = marginY;
        var x1 = w - marginX;
        var y1 = h - marginY;
        if (x1 <= x0 || y1 <= y0)
        {
            return false;
        }

        var pixelThreshold = (int)Math.Clamp(10 + sensitivity * 1.1, 14, 52);
        var minFraction = Math.Clamp(0.018 - (sensitivity - 4) * 0.00035, 0.006, 0.03);
        var innerW = x1 - x0;
        var innerH = y1 - y0;
        var step = Math.Max(2, (int)Math.Sqrt(innerW * innerH / 2500.0));
        var sampleCount = ((innerW + step - 1) / step) * ((innerH + step - 1) / step);
        var minChanged = Math.Max(12, (int)Math.Ceiling(sampleCount * minFraction));

        var prevData = previous.LockBits(
            new Rectangle(0, 0, w, h),
            ImageLockMode.ReadOnly,
            PixelFormat.Format24bppRgb);
        var currData = current.LockBits(
            new Rectangle(0, 0, w, h),
            ImageLockMode.ReadOnly,
            PixelFormat.Format24bppRgb);

        try
        {
            var changed = 0;
            long deltaSum = 0;

            for (var y = y0; y < y1; y += step)
            {
                for (var x = x0; x < x1; x += step)
                {
                    var prevOffset = y * prevData.Stride + x * 3;
                    var currOffset = y * currData.Stride + x * 3;
                    var dB = Math.Abs(Read(prevData, prevOffset) - Read(currData, currOffset));
                    var dG = Math.Abs(Read(prevData, prevOffset + 1) - Read(currData, currOffset + 1));
                    var dR = Math.Abs(Read(prevData, prevOffset + 2) - Read(currData, currOffset + 2));
                    var max = Math.Max(dR, Math.Max(dG, dB));
                    if (max < pixelThreshold)
                    {
                        continue;
                    }

                    changed++;
                    deltaSum += max;
                }
            }

            if (changed < minChanged)
            {
                return false;
            }

            var meanOnChanged = deltaSum / (double)changed;
            var meanThreshold = pixelThreshold + sensitivity * 0.35;
            return meanOnChanged >= meanThreshold;
        }
        finally
        {
            previous.UnlockBits(prevData);
            current.UnlockBits(currData);
        }
    }

    private static byte Read(BitmapData data, int offset) => Marshal.ReadByte(data.Scan0, offset);

    private static bool TryLoadBitmap(ReadOnlySpan<byte> png, out Bitmap bitmap)
    {
        bitmap = null!;
        try
        {
            using var stream = new MemoryStream(png.ToArray());
            bitmap = new Bitmap(stream);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool HasCompressedByteChange(ReadOnlySpan<byte> previous, ReadOnlySpan<byte> current, double sensitivity)
    {
        if (previous.Length != current.Length)
        {
            return true;
        }

        var threshold = Math.Clamp(sensitivity * 2.2, 12, 80);
        long deltaSum = 0;
        var step = Math.Max(1, previous.Length / 8000);
        for (var i = 0; i < previous.Length; i += step)
        {
            deltaSum += Math.Abs(previous[i] - current[i]);
        }

        var samples = (previous.Length + step - 1) / step;
        return deltaSum / (double)samples >= threshold;
    }
}