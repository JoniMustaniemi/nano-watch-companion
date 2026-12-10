namespace NanoWatch.Core.Models;

public sealed record NormalizedRect(double X, double Y, double Width, double Height)
{
    public static NormalizedRect Full => new(0, 0, 1, 1);

    public (int X, int Y, int Width, int Height) ToPixels(int monitorWidth, int monitorHeight)
    {
        var x = (int)Math.Round(X * monitorWidth);
        var y = (int)Math.Round(Y * monitorHeight);
        var w = Math.Max(1, (int)Math.Round(Width * monitorWidth));
        var h = Math.Max(1, (int)Math.Round(Height * monitorHeight));
        return (x, y, w, h);
    }
}
