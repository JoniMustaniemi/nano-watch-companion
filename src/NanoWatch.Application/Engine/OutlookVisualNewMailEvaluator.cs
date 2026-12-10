using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Engine;

/// <summary>
/// Visual Outlook new-mail: mail-list region change, confirmed by unread badge digits going up.
/// </summary>
public sealed class OutlookVisualNewMailEvaluator : IWatchConditionEvaluator
{
    private readonly IOcrService _ocr;
    private readonly object _digitGate = new();
    private readonly Dictionary<string, int> _digitBaselines = new(StringComparer.OrdinalIgnoreCase);

    public OutlookVisualNewMailEvaluator(IOcrService ocr)
    {
        _ocr = ocr;
    }

    public WatchConditionType ConditionType => WatchConditionType.OutlookVisualNewMail;

    public async Task<WatchEvaluationResult> EvaluateAsync(
        WatchRule rule,
        byte[] captureBytes,
        WatchEvaluationContext context,
        CancellationToken cancellationToken)
    {
        var listChanged = context.EvaluateRegionChanged(rule.Id, captureBytes, rule.ChangeSensitivity);
        var hasDigitCrop = rule.DigitsRegion is { Width: > 0, Height: > 0 }
            && context.SecondaryCapture is { Length: > 0 };

        if (!hasDigitCrop)
        {
            return listChanged
                ? WatchEvaluationResult.Ok(matched: true, "Mail list changed.")
                : WatchEvaluationResult.Ok(matched: false, "No significant list change.");
        }

        var ocrText = await _ocr.RecognizePngAsync(context.SecondaryCapture!, cancellationToken)
            .ConfigureAwait(false);
        var count = OcrDigitParser.ReadCount(ocrText);

        lock (_digitGate)
        {
            if (!_digitBaselines.TryGetValue(rule.Id, out var previous))
            {
                _digitBaselines[rule.Id] = count;
                return WatchEvaluationResult.Ok(
                    matched: false,
                    $"Unread badge baseline {count}.");
            }

            if (count > previous)
            {
                _digitBaselines[rule.Id] = count;
                if (!listChanged)
                {
                    return WatchEvaluationResult.Ok(
                        matched: false,
                        $"Unread badge {previous} → {count}, waiting for list change.");
                }

                return WatchEvaluationResult.Ok(
                    matched: true,
                    $"Unread badge {previous} → {count} and mail list changed.");
            }

            if (count != previous)
            {
                _digitBaselines[rule.Id] = count;
            }

            if (listChanged)
            {
                return WatchEvaluationResult.Ok(
                    matched: false,
                    $"Mail list changed; unread badge still {count}.");
            }

            return WatchEvaluationResult.Ok(matched: false, $"Unread badge {count}.");
        }
    }
}