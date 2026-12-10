using NanoWatch.Core.Capture;
using NanoWatch.Core.Diagnostics;
using NanoWatch.Core.Models;
using NanoWatch.Core.Monitors;
using NanoWatch.Core.Ocr;
using NanoWatch.Core.Regions;
using NanoWatch.Core.Storage;

namespace NanoWatch.Core.Engine;

public sealed class WatchEngine : IAsyncDisposable
{
    private readonly IScreenCapture _capture;
    private readonly IOcrService _ocr;
    private readonly RuleStore _ruleStore;
    private readonly CooldownTracker _cooldown = new();
    private readonly Dictionary<string, byte[]> _baselines = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();
    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;

    public event Action<WatchMatchEvent>? MatchDetected;

    public WatchEngine(IScreenCapture capture, IOcrService ocr, RuleStore ruleStore)
    {
        _capture = capture;
        _ocr = ocr;
        _ruleStore = ruleStore;
    }

    public bool IsRunning => _loopTask is { IsCompleted: false };

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        _loopCts = new CancellationTokenSource();
        WatchDebugTrace.Instance.SetEngineSummary("running");
        WatchDebugTrace.Instance.Log("Engine started.");
        _loopTask = Task.Run(() => RunLoopAsync(_loopCts.Token));
    }

    public async Task StopAsync()
    {
        if (_loopCts is null)
        {
            return;
        }

        await _loopCts.CancelAsync().ConfigureAwait(false);
        if (_loopTask is not null)
        {
            try
            {
                await _loopTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // expected
            }
        }

        _loopCts.Dispose();
        _loopCts = null;
        _loopTask = null;
        WatchDebugTrace.Instance.SetEngineSummary("stopped");
        WatchDebugTrace.Instance.Log("Engine stopped.");
    }

    public async Task<WatchEvaluationResult> EvaluateOnceAsync(WatchRule rule, CancellationToken cancellationToken = default)
    {
        var monitor = MonitorEnumerator.FindById(rule.MonitorId);
        if (monitor is null)
        {
            return WatchEvaluationResult.Fail("Monitor not found.");
        }

        var bytes = CaptureRule(rule, monitor);
        return await EvaluateRuleBytesAsync(rule, bytes, forceNotify: true, cancellationToken).ConfigureAwait(false);
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var rules = _ruleStore.Load().Where(r => r.Enabled).ToList();
            WatchDebugTrace.Instance.SetEngineSummary($"running · {rules.Count} rule(s)");
            foreach (var rule in rules)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                var monitor = MonitorEnumerator.FindById(rule.MonitorId);
                if (monitor is null)
                {
                    WatchDebugTrace.Instance.Log($"skip · {rule.Name}: monitor missing");
                    continue;
                }

                byte[] bytes;
                try
                {
                    bytes = CaptureRule(rule, monitor);
                }
                catch (Exception ex)
                {
                    WatchDebugTrace.Instance.Log($"capture error · {rule.Name}: {ex.Message}");
                    continue;
                }

                var result = await EvaluateRuleBytesAsync(rule, bytes, forceNotify: false, cancellationToken)
                    .ConfigureAwait(false);
                WatchDebugTrace.Instance.LogEvaluation(rule.Name, result);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(1.5), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private byte[] CaptureRule(WatchRule rule, MonitorInfo monitor)
    {
        var (x, y, w, h) = RegionMapper.ToPixelRect(rule.Region, monitor);
        return _capture.CaptureRegion(monitor, x, y, w, h);
    }

    private async Task<WatchEvaluationResult> EvaluateRuleBytesAsync(
        WatchRule rule,
        byte[] bytes,
        bool forceNotify,
        CancellationToken cancellationToken)
    {
        switch (rule.ConditionType)
        {
            case WatchConditionType.RegionChanged:
            {
                var changed = EvaluateRegionChanged(rule.Id, bytes, rule.ChangeSensitivity);
                if (!changed)
                {
                    return WatchEvaluationResult.Ok(matched: false, "No significant change.");
                }

                return MaybeFire(rule, bytes, "Region changed.", forceNotify);
            }
            case WatchConditionType.TextContains:
            {
                var text = await _ocr.RecognizePngAsync(bytes, cancellationToken).ConfigureAwait(false);
                var comparison = rule.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                if (!text.Contains(rule.TextPattern, comparison))
                {
                    return WatchEvaluationResult.Ok(matched: false, $"OCR: \"{TrimPreview(text)}\"");
                }

                return MaybeFire(rule, bytes, $"Text matched: {rule.TextPattern}", forceNotify);
            }
            default:
                return WatchEvaluationResult.Fail("Unknown condition.");
        }
    }

    private WatchEvaluationResult MaybeFire(WatchRule rule, byte[] bytes, string summary, bool forceNotify)
    {
        if (!forceNotify && !_cooldown.TryAcquire(rule.Id, rule.CooldownSeconds))
        {
            return WatchEvaluationResult.Ok(matched: true, "Matched (cooldown).");
        }

        if (forceNotify)
        {
            _cooldown.TryAcquire(rule.Id, 0);
        }

        var evt = new WatchMatchEvent
        {
            EventId = Guid.NewGuid().ToString("N"),
            RuleId = rule.Id,
            RuleName = rule.Name,
            MonitorId = rule.MonitorId,
            Summary = summary,
            ThumbnailPng = bytes,
        };
        WatchDebugTrace.Instance.LogMatch(evt);
        MatchDetected?.Invoke(evt);
        return WatchEvaluationResult.Ok(matched: true, summary);
    }

    private bool EvaluateRegionChanged(string ruleId, byte[] current, double sensitivity)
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

    private static string TrimPreview(string text)
    {
        var trimmed = text.ReplaceLineEndings(" ").Trim();
        return trimmed.Length <= 80 ? trimmed : trimmed[..80] + "…";
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
    }
}

public sealed record WatchEvaluationResult(bool Success, bool Matched, string Message)
{
    public static WatchEvaluationResult Ok(bool matched, string message) => new(true, matched, message);
    public static WatchEvaluationResult Fail(string message) => new(false, false, message);
}