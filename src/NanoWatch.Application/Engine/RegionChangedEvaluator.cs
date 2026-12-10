using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Engine;

public sealed class RegionChangedEvaluator : IWatchConditionEvaluator
{
    public WatchConditionType ConditionType => WatchConditionType.RegionChanged;

    public Task<WatchEvaluationResult> EvaluateAsync(
        WatchRule rule,
        byte[] captureBytes,
        WatchEvaluationContext context,
        CancellationToken cancellationToken)
    {
        var changed = context.EvaluateRegionChanged(rule.Id, captureBytes, rule.ChangeSensitivity);
        if (!changed)
        {
            return Task.FromResult(WatchEvaluationResult.Ok(matched: false, "No significant change."));
        }

        return Task.FromResult(WatchEvaluationResult.Ok(matched: true, "Region changed."));
    }
}