using NanoWatch.Domain.Abstractions;

namespace NanoWatch.Infrastructure.Ocr;

/// <summary>
/// Placeholder until Windows.Media.Ocr is wired (requires Windows SDK / WinRT on the App host).
/// </summary>
public sealed class StubOcrService : IOcrService
{
    public Task<string> RecognizePngAsync(byte[] pngBytes, CancellationToken cancellationToken = default) =>
        Task.FromResult("");
}