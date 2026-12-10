namespace NanoWatch.Application.Engine;

public static class RegionChangeDetector
{
    public static bool HasChanged(ReadOnlySpan<byte> previous, ReadOnlySpan<byte> current, double sensitivity)
    {
        if (previous.Length == 0 || current.Length == 0 || previous.Length != current.Length)
        {
            return true;
        }

        var threshold = Math.Clamp(sensitivity, 1.0, 255.0);
        long deltaSum = 0;
        var step = Math.Max(1, previous.Length / 8000);
        for (var i = 0; i < previous.Length; i += step)
        {
            deltaSum += Math.Abs(previous[i] - current[i]);
        }

        var samples = (previous.Length + step - 1) / step;
        var meanDelta = deltaSum / (double)samples;
        return meanDelta >= threshold;
    }
}