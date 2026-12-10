using System.Runtime.InteropServices.WindowsRuntime;
using NanoWatch.Domain.Abstractions;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace NanoWatch.Infrastructure.Ocr;

public sealed class WinRtOcrService : IOcrService
{
    private readonly OcrEngine? _engine;

    public WinRtOcrService()
    {
        _engine = OcrEngine.TryCreateFromUserProfileLanguages()
                  ?? OcrEngine.TryCreateFromLanguage(new Language("fi-FI"))
                  ?? OcrEngine.TryCreateFromLanguage(new Language("en-US"));
    }

    public async Task<string> RecognizePngAsync(byte[] pngBytes, CancellationToken cancellationToken = default)
    {
        if (_engine is null || pngBytes.Length == 0)
        {
            return "";
        }

        pngBytes = OcrPngUpscaler.UpscaleIfSmall(pngBytes);

        try
        {
            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(pngBytes.AsBuffer()).AsTask(cancellationToken).ConfigureAwait(false);
            stream.Seek(0);

            var decoder = await BitmapDecoder.CreateAsync(stream).AsTask(cancellationToken).ConfigureAwait(false);
            using var bitmap = await decoder
                .GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied)
                .AsTask(cancellationToken)
                .ConfigureAwait(false);

            var result = await _engine.RecognizeAsync(bitmap).AsTask(cancellationToken).ConfigureAwait(false);
            return result?.Text ?? "";
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return "";
        }
    }
}