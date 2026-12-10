namespace NanoWatch.Application.Engine;

public sealed class WatchEvaluationContext
{
    private readonly CooldownTracker _cooldown;
    private readonly Dictionary<string, byte[]> _baselines;
    private readonly object _gate;

    /// <summary>Optional second crop (e.g. unread badge) captured by the engine for this evaluation.</summary>
    public byte[]? SecondaryCapture { get; set; }

    public WatchEvaluationContext(
        CooldownTracker cooldown,
        Dictionary<string, byte[]> baselines,
        object gate)
    {
        _cooldown = cooldown;
        _baselines = baselines;
        _gate = gate;
    }

    public bool EvaluateRegionChanged(string ruleId, byte[] current, double sensitivity)
    {
        lock (_gate)
        {
            if (!_baselines.TryGetValue(ruleId, out var previous))
            {
                _baselines[ruleId] = current;
                return false;
            }

            if (!RegionChangeDetector.HasChanged(previous, current, sensitivity))
            {
                return false;
            }

            _baselines[ruleId] = current;
            return true;
        }
    }

    public bool TryAcquireCooldown(string ruleId, int cooldownSeconds) =>
        _cooldown.TryAcquire(ruleId, cooldownSeconds);
}