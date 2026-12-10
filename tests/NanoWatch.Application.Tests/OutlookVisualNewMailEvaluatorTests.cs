using NanoWatch.Application.Engine;
using NanoWatch.Application.Tests.Support;
using NanoWatch.Domain.Models;
using Xunit;

namespace NanoWatch.Application.Tests;

public class OutlookVisualNewMailEvaluatorTests
{
    [Fact]
    public async Task List_only_matches_when_pixels_change()
    {
        var ocr = new FakeOcrService { Text = "" };
        var evaluator = new OutlookVisualNewMailEvaluator(ocr);
        var cooldown = new CooldownTracker();
        var baselines = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var context = new WatchEvaluationContext(cooldown, baselines, new object());
        var rule = new WatchRule
        {
            Id = "o1",
            ConditionType = WatchConditionType.OutlookVisualNewMail,
            ChangeSensitivity = 5,
        };

        var first = await evaluator.EvaluateAsync(rule, new byte[] { 1, 1, 1 }, context, CancellationToken.None);
        Assert.False(first.Matched);

        var second = await evaluator.EvaluateAsync(rule, new byte[] { 200, 200, 200 }, context, CancellationToken.None);
        Assert.True(second.Matched);
    }

    [Fact]
    public async Task Requires_badge_increase_and_list_change()
    {
        var ocr = new FakeOcrService { Text = "2" };
        var evaluator = new OutlookVisualNewMailEvaluator(ocr);
        var cooldown = new CooldownTracker();
        var baselines = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var context = new WatchEvaluationContext(cooldown, baselines, new object())
        {
            SecondaryCapture = new byte[] { 9 },
        };
        var rule = new WatchRule
        {
            Id = "o2",
            ConditionType = WatchConditionType.OutlookVisualNewMail,
            ChangeSensitivity = 5,
            DigitsRegion = new NormalizedRect(0.01, 0.16, 0.13, 0.10),
        };

        var baseline = await evaluator.EvaluateAsync(rule, new byte[] { 1, 1, 1 }, context, CancellationToken.None);
        Assert.False(baseline.Matched);
        Assert.Contains("baseline", baseline.Message, StringComparison.OrdinalIgnoreCase);

        var listOnly = await evaluator.EvaluateAsync(rule, new byte[] { 200, 200, 200 }, context, CancellationToken.None);
        Assert.False(listOnly.Matched);

        ocr.Text = "3";
        context.SecondaryCapture = new byte[] { 10 };
        var both = await evaluator.EvaluateAsync(rule, new byte[] { 10, 10, 10 }, context, CancellationToken.None);
        Assert.True(both.Matched);
        Assert.Contains("3", both.Message);
    }

    [Fact]
    public async Task Digit_increase_without_list_change_does_not_match()
    {
        var ocr = new FakeOcrService { Text = "1" };
        var evaluator = new OutlookVisualNewMailEvaluator(ocr);
        var context = new WatchEvaluationContext(
            new CooldownTracker(),
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase),
            new object())
        {
            SecondaryCapture = new byte[] { 1 },
        };
        var rule = new WatchRule
        {
            Id = "o3",
            DigitsRegion = new NormalizedRect(0, 0, 0.1, 0.1),
            ChangeSensitivity = 5,
        };

        _ = await evaluator.EvaluateAsync(rule, new byte[] { 5, 5, 5 }, context, CancellationToken.None);
        ocr.Text = "4";
        var result = await evaluator.EvaluateAsync(rule, new byte[] { 5, 5, 5 }, context, CancellationToken.None);
        Assert.False(result.Matched);
        Assert.Contains("waiting for list change", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Digit_decrease_does_not_match()
    {
        var ocr = new FakeOcrService { Text = "8" };
        var evaluator = new OutlookVisualNewMailEvaluator(ocr);
        var context = new WatchEvaluationContext(
            new CooldownTracker(),
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase),
            new object())
        {
            SecondaryCapture = new byte[] { 1 },
        };
        var rule = new WatchRule
        {
            Id = "o4",
            DigitsRegion = new NormalizedRect(0, 0, 0.1, 0.1),
            ChangeSensitivity = 5,
        };

        _ = await evaluator.EvaluateAsync(rule, new byte[] { 1, 1, 1 }, context, CancellationToken.None);
        ocr.Text = "2";
        var result = await evaluator.EvaluateAsync(rule, new byte[] { 250, 250, 250 }, context, CancellationToken.None);
        Assert.False(result.Matched);
    }
}