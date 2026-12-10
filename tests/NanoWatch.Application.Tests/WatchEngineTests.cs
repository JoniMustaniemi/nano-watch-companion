using NanoWatch.Application.Engine;
using NanoWatch.Application.Tests.Support;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;
using Xunit;

namespace NanoWatch.Application.Tests;

public class WatchEngineTests
{
  private static readonly MonitorInfo Monitor = new("mon-1", "Display", 0, 0, 1920, 1080, true);

    [Fact]
    public async Task EvaluateOnce_fires_match_after_baseline_established()
    {
        var capture = new FakeScreenCapture { NextCapture = new byte[] { 10, 10, 10 } };
        var rules = new FakeRuleStore
        {
            Rules = new List<WatchRule>
            {
                new()
                {
                    Id = "r1",
                    Name = "Test",
                    MonitorId = Monitor.Id,
                    ConditionType = WatchConditionType.RegionChanged,
                    ChangeSensitivity = 5,
                    CooldownSeconds = 0,
                },
            },
        };
        var monitors = new FakeMonitorProvider { Monitors = new List<MonitorInfo> { Monitor } };
        var diagnostics = new FakeDiagnostics();
        var engine = CreateEngine(capture, rules, monitors, diagnostics);

        var first = await engine.EvaluateOnceAsync(rules.Rules[0]);
        Assert.False(first.Matched);

        capture.NextCapture = new byte[] { 250, 250, 250 };
        var second = await engine.EvaluateOnceAsync(rules.Rules[0]);
        Assert.False(second.Matched);

        var third = await engine.EvaluateOnceAsync(rules.Rules[0]);
        Assert.True(third.Matched);
    }

    [Fact]
    public async Task EvaluateOnce_returns_fail_when_monitor_missing()
    {
        var capture = new FakeScreenCapture();
        var rule = new WatchRule { Id = "r2", MonitorId = "missing" };
        var rules = new FakeRuleStore { Rules = new List<WatchRule> { rule } };
        var monitors = new FakeMonitorProvider { Monitors = new List<MonitorInfo> { Monitor } };
        var engine = CreateEngine(capture, rules, monitors, new FakeDiagnostics());

        var result = await engine.EvaluateOnceAsync(rule);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task EvaluateOnce_raises_match_event()
    {
        var capture = new FakeScreenCapture { NextCapture = new byte[] { 5, 5, 5 } };
        var rule = new WatchRule
        {
            Id = "r3",
            Name = "Event",
            MonitorId = Monitor.Id,
            CooldownSeconds = 0,
        };
        var rules = new FakeRuleStore { Rules = new List<WatchRule> { rule } };
        var monitors = new FakeMonitorProvider { Monitors = new List<MonitorInfo> { Monitor } };
        var diagnostics = new FakeDiagnostics();
        var engine = CreateEngine(capture, rules, monitors, diagnostics);
        WatchMatchEvent? seen = null;
        engine.MatchDetected += e => seen = e;

        _ = await engine.EvaluateOnceAsync(rule);
        capture.NextCapture = new byte[] { 200, 200, 200 };
        _ = await engine.EvaluateOnceAsync(rule);
        _ = await engine.EvaluateOnceAsync(rule);

        Assert.NotNull(seen);
        Assert.Equal("r3", seen!.RuleId);
    }

    private static WatchEngine CreateEngine(
        FakeScreenCapture capture,
        FakeRuleStore rules,
        FakeMonitorProvider monitors,
        FakeDiagnostics diagnostics)
    {
        IWatchConditionEvaluator[] evaluators =
        [
            new RegionChangedEvaluator(),
            new TextContainsEvaluator(new FakeOcrService()),
        ];
        return new WatchEngine(
            capture,
            new FakeWindowRegionCapture(),
            rules,
            monitors,
            diagnostics,
            new FakeOcrService(),
            evaluators,
            new FakeRegionChangeAnalyzer());
    }
}