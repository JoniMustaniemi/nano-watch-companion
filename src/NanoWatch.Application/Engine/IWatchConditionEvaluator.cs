using NanoWatch.Domain.Models;

namespace NanoWatch.Application.Engine;

public interface IWatchConditionEvaluator
{
    WatchConditionType ConditionType { get; }

    Task<WatchEvaluationResult> EvaluateAsync(
        WatchRule rule,
        byte[] captureBytes,
        WatchEvaluationContext context,
        CancellationToken cancellationToken);
}