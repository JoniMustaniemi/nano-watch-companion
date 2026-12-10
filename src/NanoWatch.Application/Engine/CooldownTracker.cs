namespace NanoWatch.Application.Engine;

public sealed class CooldownTracker
{
    private readonly Dictionary<string, DateTimeOffset> _lastFired = new(StringComparer.OrdinalIgnoreCase);

    public bool TryAcquire(string ruleId, int cooldownSeconds)
    {
        if (cooldownSeconds <= 0)
        {
            return true;
        }

        if (_lastFired.TryGetValue(ruleId, out var last))
        {
            if (DateTimeOffset.UtcNow - last < TimeSpan.FromSeconds(cooldownSeconds))
            {
                return false;
            }
        }

        _lastFired[ruleId] = DateTimeOffset.UtcNow;
        return true;
    }
}