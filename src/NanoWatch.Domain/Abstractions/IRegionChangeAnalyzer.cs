namespace NanoWatch.Domain.Abstractions;

/// <summary>Compares capture PNGs and returns true only for meaningful visual changes.</summary>
public interface IRegionChangeAnalyzer
{
    bool HasMeaningfulChange(ReadOnlySpan<byte> previousPng, ReadOnlySpan<byte> currentPng, double sensitivity);
}