using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Engine;

public sealed class TextContainsEvaluator : IWatchConditionEvaluator
{
    private readonly IOcrService _ocr;

    public TextContainsEvaluator(IOcrService ocr)
    {
        _ocr = ocr;
    }

    public WatchConditionType ConditionType => WatchConditionType.TextContains;

    public async Task<WatchEvaluationResult> EvaluateAsync(
        WatchRule rule,
        byte[] captureBytes,
        WatchEvaluationContext context,
        CancellationToken cancellationToken)
    {
        var text = await _ocr.RecognizePngAsync(captureBytes, cancellationToken).ConfigureAwait(false);
        if (!RulePatternMatcher.Contains(text, rule.TextPattern, rule.CaseSensitive))
        {
            return WatchEvaluationResult.Ok(matched: false, $"OCR: \"{TrimPreview(text)}\"");
        }

        return WatchEvaluationResult.Ok(matched: true, $"Text matched: {rule.TextPattern}");
    }

    private static string TrimPreview(string text)
    {
        var trimmed = text.ReplaceLineEndings(" ").Trim();
        return trimmed.Length <= 80 ? trimmed : trimmed[..80] + "…";
    }
}