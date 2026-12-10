using NanoWatch.Application.Rules;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Engine;

/// <summary>
/// Outlook web/desktop unread view: alert when "Ei lukemattomia viestejä" (or equivalent) leaves the center crop.
/// </summary>
public sealed class OutlookEmptyInboxEvaluator : IWatchConditionEvaluator
{
    private const string DefaultEmptyPhrase = "Ei lukemattomia viestejä|No unread messages|We didn't find anything";

    private readonly IOcrService _ocr;
    private readonly object _gate = new();
    private readonly Dictionary<string, bool?> _hadEmptyInboxText = new(StringComparer.OrdinalIgnoreCase);

    public OutlookEmptyInboxEvaluator(IOcrService ocr)
    {
        _ocr = ocr;
    }

    public WatchConditionType ConditionType => WatchConditionType.OutlookEmptyInboxCleared;

    public async Task<WatchEvaluationResult> EvaluateAsync(
        WatchRule rule,
        byte[] captureBytes,
        WatchEvaluationContext context,
        CancellationToken cancellationToken)
    {
        var marker = string.IsNullOrWhiteSpace(rule.TextPattern) ? DefaultEmptyPhrase : rule.TextPattern;
        var ocrText = await _ocr.RecognizePngAsync(captureBytes, cancellationToken).ConfigureAwait(false);
        var hasEmpty = RulePatternMatcher.Contains(ocrText, marker, caseSensitive: false);

        lock (_gate)
        {
            var previous = _hadEmptyInboxText.GetValueOrDefault(rule.Id);
            _hadEmptyInboxText[rule.Id] = hasEmpty;

            if (previous == true && !hasEmpty)
            {
                return WatchEvaluationResult.Ok(matched: true, OutlookWatchLabels.NewMailAlert);
            }

            if (previous is null)
            {
                return hasEmpty
                    ? WatchEvaluationResult.Ok(matched: false, "Empty inbox message visible; watching.")
                    : WatchEvaluationResult.Ok(
                        matched: false,
                        "Inbox already showing mail; open unread filter with empty state to arm this rule.");
            }

            return hasEmpty
                ? WatchEvaluationResult.Ok(matched: false, "Still showing empty inbox message.")
                : WatchEvaluationResult.Ok(matched: false, $"No empty-inbox phrase ({TrimPreview(ocrText)}).");
        }
    }

    private static string TrimPreview(string text)
    {
        var trimmed = text.ReplaceLineEndings(" ").Trim();
        return trimmed.Length <= 60 ? trimmed : trimmed[..60] + "…";
    }
}