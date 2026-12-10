using NanoWatch.Application.Engine;
using NanoWatch.Application.Tests.Support;
using NanoWatch.Domain.Models;
using Xunit;

namespace NanoWatch.Application.Tests;

public class OutlookEmptyInboxEvaluatorTests
{
    [Fact]
    public async Task Alerts_when_empty_phrase_disappears()
    {
        var ocr = new FakeOcrService { Text = "Ei lukemattomia viestejä" };
        var evaluator = new OutlookEmptyInboxEvaluator(ocr);
        var context = NewContext();
        var rule = new WatchRule
        {
            Id = "e1",
            ConditionType = WatchConditionType.OutlookEmptyInboxCleared,
            TextPattern = "Ei lukemattomia viestejä",
        };

        var armed = await evaluator.EvaluateAsync(rule, new byte[] { 1 }, context, CancellationToken.None);
        Assert.False(armed.Matched);

        ocr.Text = "Office J.K Primeco uusi viesti";
        var alert = await evaluator.EvaluateAsync(rule, new byte[] { 2 }, context, CancellationToken.None);
        Assert.True(alert.Matched);
        Assert.Equal("Outlook - Mail", alert.Message);
    }

    private static WatchEvaluationContext NewContext() =>
        new(new CooldownTracker(), new Dictionary<string, byte[]>(), new object(), new FakeRegionChangeAnalyzer());
}