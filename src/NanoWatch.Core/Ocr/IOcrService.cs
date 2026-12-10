namespace NanoWatch.Core.Ocr;

public interface IOcrService
{
    Task<string> RecognizePngAsync(byte[] pngBytes, CancellationToken cancellationToken = default);
}