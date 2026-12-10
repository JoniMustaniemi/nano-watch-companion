namespace NanoWatch.Domain.Abstractions;

public interface IWatchDiagnostics
{
    event Action? Changed;

    int MaxLines { get; set; }

    /// <summary>When false (default), routine per-rule poll results are not written to the log.</summary>
    bool VerboseRuleEvaluations { get; set; }

    void SetSessionSummary(string text);
    void SetEngineSummary(string text);
    void SetNanoSummary(string text);
    void Log(string message);
    void LogEvaluation(string ruleName, bool matched, string message);
    void LogMatch(string ruleName, string monitorId, string summary);
    string BuildDisplayText();
    void ClearLog();
}