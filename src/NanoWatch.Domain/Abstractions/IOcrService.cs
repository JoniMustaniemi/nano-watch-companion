namespace NanoWatch.Domain.Abstractions;

public interface IOcrService
{
    Task<string> RecognizePngAsync(byte[] pngBytes, CancellationToken cancellationToken = default);
}