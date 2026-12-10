using NanoWatch.Domain.Abstractions;

namespace NanoWatch.Application.Engine;

public sealed class WatchEvaluationContext
{
    private readonly CooldownTracker _cooldown;
    private readonly Dictionary<string, byte[]> _baselines;
    private readonly Dictionary<string, int> _regionChangeStreak = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate;
    private readonly IRegionChangeAnalyzer _regionChangeAnalyzer;

    public WatchEvaluationContext(
        CooldownTracker cooldown,
        Dictionary<string, byte[]> baselines,
        object gate,
        IRegionChangeAnalyzer regionChangeAnalyzer)
    {
        _cooldown = cooldown;
        _baselines = baselines;
        _gate = gate;
        _regionChangeAnalyzer = regionChangeAnalyzer;
    }

    public bool EvaluateRegionChanged(string ruleId, byte[] current, double sensitivity, int requiredStreak = 2)
    {
        requiredStreak = Math.Max(1, requiredStreak);
        lock (_gate)
        {
            if (!_baselines.TryGetValue(ruleId, out var previous))
            {
                _baselines[ruleId] = current;
                _regionChangeStreak.Remove(ruleId);
                return false;
            }

            if (!_regionChangeAnalyzer.HasMeaningfulChange(previous, current, sensitivity))
            {
                _regionChangeStreak.Remove(ruleId);
                return false;
            }

            var streak = _regionChangeStreak.GetValueOrDefault(ruleId) + 1;
            _regionChangeStreak[ruleId] = streak;
            if (streak < requiredStreak)
            {
                return false;
            }

            _regionChangeStreak.Remove(ruleId);
            _baselines[ruleId] = current;
            return true;
        }
    }

    public bool TryAcquireCooldown(string ruleId, int cooldownSeconds) =>
        _cooldown.TryAcquire(ruleId, cooldownSeconds);
}