namespace NanoWatch.Domain.Models;

public enum CaptureRegionOverlayKind
{
    Primary,
    Secondary,
    Gate,
}

public sealed record CaptureRegionOverlayItem(
    string Label,
    double X,
    double Y,
    double Width,
    double Height,
    CaptureRegionOverlayKind Kind);