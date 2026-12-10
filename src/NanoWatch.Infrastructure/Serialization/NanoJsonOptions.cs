using System.Text.Json;

namespace NanoWatch.Infrastructure.Serialization;

public static class NanoJsonOptions
{
    public static JsonSerializerOptions Api { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public static JsonSerializerOptions Storage { get; } = new() { WriteIndented = true };
}