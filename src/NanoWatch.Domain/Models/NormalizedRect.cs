namespace NanoWatch.Domain.Models;

public sealed record NormalizedRect(double X, double Y, double Width, double Height)
{
    public static NormalizedRect Full => new(0, 0, 1, 1);

    /// <summary>Default screen crop inside the Nano border (~2–3% margin).</summary>
    public static NormalizedRect ScreenCaptureInset => new(0.022, 0.032, 0.956, 0.932);

    public bool Intersects(NormalizedRect other) =>
        X < other.X + other.Width
        && X + Width > other.X
        && Y < other.Y + other.Height
        && Y + Height > other.Y;

    public (int X, int Y, int Width, int Height) ToPixels(int monitorWidth, int monitorHeight)
    {
        var x = (int)Math.Round(X * monitorWidth);
        var y = (int)Math.Round(Y * monitorHeight);
        var w = Math.Max(1, (int)Math.Round(Width * monitorWidth));
        var h = Math.Max(1, (int)Math.Round(Height * monitorHeight));
        return (x, y, w, h);
    }
}