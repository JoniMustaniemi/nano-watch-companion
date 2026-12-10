using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;
using NanoWatch.Application.Regions;

namespace NanoWatch.Application.Engine;

public sealed class WatchEngine : IAsyncDisposable
{
    private readonly IScreenCapture _capture;
    private readonly IWindowRegionCapture _windowCapture;
    private readonly IRuleStore _ruleStore;
    private readonly IMonitorProvider _monitors;
    private readonly IWatchDiagnostics _diagnostics;
    private readonly IOcrService _ocr;
    private readonly ICaptureOverlaySuppression? _overlaySuppression;
    private readonly Dictionary<WatchConditionType, IWatchConditionEvaluator> _evaluators;
    private readonly CooldownTracker _cooldown = new();
    private readonly Dictionary<string, byte[]> _baselines = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();
    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;
    private readonly HashSet<string> _skipNoticeLogged = new(StringComparer.OrdinalIgnoreCase);
    private bool _lastCaptureUsedWindowBinding;

    public event Action<WatchMatchEvent>? MatchDetected;

    public WatchEngine(
        IScreenCapture capture,
        IWindowRegionCapture windowCapture,
        IRuleStore ruleStore,
        IMonitorProvider monitors,
        IWatchDiagnostics diagnostics,
        IOcrService ocr,
        IEnumerable<IWatchConditionEvaluator> evaluators,
        ICaptureOverlaySuppression? overlaySuppression = null)
    {
        _capture = capture;
        _windowCapture = windowCapture;
        _ruleStore = ruleStore;
        _monitors = monitors;
        _diagnostics = diagnostics;
        _ocr = ocr;
        _overlaySuppression = overlaySuppression;
        _evaluators = evaluators.ToDictionary(e => e.ConditionType);
    }

    public bool IsRunning => _loopTask is { IsCompleted: false };

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        _loopCts = new CancellationTokenSource();
        _skipNoticeLogged.Clear();
        _diagnostics.SetEngineSummary("running");
        _diagnostics.Log("Engine started.");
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
        _diagnostics.SetEngineSummary("stopped");
        _diagnostics.Log("Engine stopped.");
    }

    public async Task<WatchEvaluationResult> EvaluateOnceAsync(WatchRule rule, CancellationToken cancellationToken = default)
    {
        var monitor = _monitors.FindById(rule.MonitorId);
        if (monitor is null)
        {
            return WatchEvaluationResult.Fail("Monitor not found.");
        }

        if (!TryCaptureRule(rule, monitor, out var bytes))
        {
            return WatchEvaluationResult.Fail("App window not found on monitor.");
        }

        _ = TryCaptureDigits(rule, monitor, out var digits);
        return await EvaluateRuleBytesAsync(rule, monitor, bytes, digits, forceNotify: true, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        var evalContext = new WatchEvaluationContext(_cooldown, _baselines, _gate);
        while (!cancellationToken.IsCancellationRequested)
        {
            var rules = _ruleStore.Load().Where(r => r.Enabled).ToList();
            _diagnostics.SetEngineSummary($"running · {rules.Count} rule(s)");
            foreach (var rule in rules)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                var monitor = _monitors.FindById(rule.MonitorId);
                if (monitor is null)
                {
                    LogOnce($"monitor:{rule.Id}", $"Problem · {rule.Name}: monitor missing");
                    continue;
                }

                byte[] bytes;
                byte[]? digits = null;
                try
                {
                    if (!TryCaptureRule(rule, monitor, out bytes))
                    {
                        LogOnce(
                            $"window:{rule.Id}",
                            $"Problem · {rule.Name}: could not capture (is Outlook open on this display?)");
                        continue;
                    }

                    if (TryCaptureDigits(rule, monitor, out var digitBytes))
                    {
                        digits = digitBytes;
                    }
                }
                catch (Exception ex)
                {
                    _diagnostics.Log($"Problem · {rule.Name}: capture failed — {ex.Message}");
                    continue;
                }

                var result = await EvaluateRuleBytesAsync(
                        rule, monitor, bytes, digits, forceNotify: false, cancellationToken, evalContext)
                    .ConfigureAwait(false);
                if (!result.Success)
                {
                    LogOnce($"eval-fail:{rule.Id}", $"Problem · {rule.Name}: {result.Message}");
                    continue;
                }

                if (_diagnostics.VerboseRuleEvaluations)
                {
                    var logAsMatch = result.Matched
                        && !result.Message.Contains("cooldown", StringComparison.OrdinalIgnoreCase);
                    _diagnostics.LogEvaluation(rule.Name, logAsMatch, result.Message);
                }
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

    private void LogOnce(string key, string message)
    {
        if (_skipNoticeLogged.Add(key))
        {
            _diagnostics.Log(message);
        }
    }

    private bool TryCaptureRule(WatchRule rule, MonitorInfo monitor, out byte[] bytes) =>
        TryCaptureRegion(rule, monitor, rule.Region, rule.RegionScreenFallback, updateBinding: true, out bytes);

    private bool TryCaptureDigits(WatchRule rule, MonitorInfo monitor, out byte[] bytes)
    {
        bytes = Array.Empty<byte>();
        if (rule.DigitsRegion is not { Width: > 0, Height: > 0 })
        {
            return false;
        }

        return TryCaptureRegion(
            rule,
            monitor,
            rule.DigitsRegion,
            rule.DigitsRegionScreenFallback,
            updateBinding: false,
            out bytes);
    }

    private bool TryCaptureRegion(
        WatchRule rule,
        MonitorInfo monitor,
        NormalizedRect region,
        NormalizedRect screenFallback,
        bool updateBinding,
        out byte[] bytes)
    {
        bytes = Array.Empty<byte>();

        if (!string.IsNullOrWhiteSpace(rule.CaptureWindowTitleContains))
        {
            if (_windowCapture.TryCapture(
                    monitor,
                    rule.CaptureWindowTitleContains,
                    region,
                    out bytes))
            {
                if (updateBinding)
                {
                    _lastCaptureUsedWindowBinding = true;
                }

                return true;
            }

            if (updateBinding)
            {
                _lastCaptureUsedWindowBinding = false;
                LogOnce(
                    $"screen-fallback:{rule.Id}",
                    $"Note · {rule.Name}: using on-screen capture (keep Outlook visible on this display)");
            }

            var screenRegion = screenFallback is { Width: > 0, Height: > 0 } ? screenFallback : region;
            using var suppressFallback = MaybeSuppressOverlayForScreenCapture(monitor, screenRegion);
            var (fx, fy, fw, fh) = RegionMapper.ToPixelRect(screenRegion, monitor);
            bytes = _capture.CaptureRegion(monitor, fx, fy, fw, fh);
            return true;
        }

        if (updateBinding)
        {
            _lastCaptureUsedWindowBinding = false;
        }

        using var suppress = MaybeSuppressOverlayForScreenCapture(monitor, region);
        var (x, y, w, h) = RegionMapper.ToPixelRect(region, monitor);
        bytes = _capture.CaptureRegion(monitor, x, y, w, h);
        return true;
    }

    private IDisposable? MaybeSuppressOverlayForScreenCapture(MonitorInfo monitor, NormalizedRect screenRegion) =>
        OverlayChromeOverlap.CaptureRegionMayIncludeOverlayLabel(screenRegion)
            ? _overlaySuppression?.SuppressChromeForMonitor(monitor.Id)
            : null;

    private static NormalizedRect ResolveGateRegion(WatchRule rule, bool usedWindowBinding)
    {
        if (usedWindowBinding)
        {
            return rule.ReportOnlyIfRegion is { Width: > 0, Height: > 0 }
                ? rule.ReportOnlyIfRegion
                : new NormalizedRect(0.32, 0.09, 0.68, 0.11);
        }

        return rule.ReportOnlyIfScreenRegion is { Width: > 0, Height: > 0 }
            ? rule.ReportOnlyIfScreenRegion
            : new NormalizedRect(0.17, 0.10, 0.48, 0.13);
    }

    private bool TryCaptureGateRegion(
        WatchRule rule,
        MonitorInfo monitor,
        NormalizedRect gateRegion,
        bool usedWindowBinding,
        out byte[] bytes)
    {
        bytes = Array.Empty<byte>();

        if (usedWindowBinding
            && !string.IsNullOrWhiteSpace(rule.CaptureWindowTitleContains)
            && _windowCapture.TryCapture(monitor, rule.CaptureWindowTitleContains, gateRegion, out bytes))
        {
            return bytes.Length > 0;
        }

        using var suppress = MaybeSuppressOverlayForScreenCapture(monitor, gateRegion);
        var (x, y, w, h) = RegionMapper.ToPixelRect(gateRegion, monitor);
        bytes = _capture.CaptureRegion(monitor, x, y, w, h);
        return bytes.Length > 0;
    }

    private Task<WatchEvaluationResult> EvaluateRuleBytesAsync(
        WatchRule rule,
        MonitorInfo monitor,
        byte[] bytes,
        byte[]? secondaryBytes,
        bool forceNotify,
        CancellationToken cancellationToken,
        WatchEvaluationContext? evalContext = null)
    {
        evalContext ??= new WatchEvaluationContext(_cooldown, _baselines, _gate);
        evalContext.SecondaryCapture = secondaryBytes;

        if (!_evaluators.TryGetValue(rule.ConditionType, out var evaluator))
        {
            return Task.FromResult(WatchEvaluationResult.Fail("Unknown condition."));
        }

        return EvaluateWithEvaluatorAsync(rule, monitor, bytes, forceNotify, evalContext, evaluator, cancellationToken);
    }

    private async Task<WatchEvaluationResult> EvaluateWithEvaluatorAsync(
        WatchRule rule,
        MonitorInfo monitor,
        byte[] bytes,
        bool forceNotify,
        WatchEvaluationContext evalContext,
        IWatchConditionEvaluator evaluator,
        CancellationToken cancellationToken)
    {
        var result = await evaluator.EvaluateAsync(rule, bytes, evalContext, cancellationToken).ConfigureAwait(false);
        if (!result.Success || !result.Matched)
        {
            return result;
        }

        return await MaybeFireAsync(rule, monitor, bytes, result.Message, forceNotify, evalContext, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<WatchEvaluationResult> MaybeFireAsync(
        WatchRule rule,
        MonitorInfo monitor,
        byte[] bytes,
        string summary,
        bool forceNotify,
        WatchEvaluationContext evalContext,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(rule.ReportOnlyIfTextPattern))
        {
            var usedWindowBinding = _lastCaptureUsedWindowBinding;
            var gateRegion = ResolveGateRegion(rule, usedWindowBinding);

            if (!TryCaptureGateRegion(rule, monitor, gateRegion, usedWindowBinding, out var gateBytes))
            {
                return WatchEvaluationResult.Ok(matched: false, "Report gate: could not read filter bar.");
            }

            var ocrText = await _ocr.RecognizePngAsync(gateBytes, cancellationToken).ConfigureAwait(false);
            if (!RulePatternMatcher.Contains(ocrText, rule.ReportOnlyIfTextPattern, caseSensitive: false))
            {
                return WatchEvaluationResult.Ok(matched: false, "OCR gate text not found.");
            }
        }

        if (!forceNotify && !evalContext.TryAcquireCooldown(rule.Id, rule.CooldownSeconds))
        {
            return WatchEvaluationResult.Ok(matched: true, "Change detected (alert suppressed — cooldown).");
        }

        if (forceNotify)
        {
            evalContext.TryAcquireCooldown(rule.Id, 0);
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
        _diagnostics.LogMatch(evt.RuleName, evt.MonitorId, evt.Summary);
        MatchDetected?.Invoke(evt);
        return WatchEvaluationResult.Ok(matched: true, summary);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
    }
}