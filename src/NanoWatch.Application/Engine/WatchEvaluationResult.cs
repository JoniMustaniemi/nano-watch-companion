namespace NanoWatch.Application.Engine;

public sealed record WatchEvaluationResult(bool Success, bool Matched, string Message)
{
    public static WatchEvaluationResult Ok(bool matched, string message) => new(true, matched, message);
    public static WatchEvaluationResult Fail(string message) => new(false, false, message);
}