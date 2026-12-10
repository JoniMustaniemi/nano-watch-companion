using System.Collections.Concurrent;
using System.Text;
using NanoWatch.Application.Rules;
using NanoWatch.Domain.Abstractions;

namespace NanoWatch.App.Diagnostics;

public sealed class DebugWatchDiagnostics : IWatchDiagnostics
{
    private readonly ConcurrentQueue<string> _lines = new();
    private readonly object _summaryGate = new();
    private string _sessionSummary = "Idle";
    private string _engineSummary = "stopped";
    private string _nanoSummary = "local-only";

    public event Action? Changed;

    public int MaxLines { get; set; } = 80;

    public bool VerboseRuleEvaluations { get; set; }

    public void SetSessionSummary(string text)
    {
        if (!TryUpdateSummary(ref _sessionSummary, text))
        {
            return;
        }

        Changed?.Invoke();
    }

    public void SetEngineSummary(string text)
    {
        if (!TryUpdateSummary(ref _engineSummary, text))
        {
            return;
        }

        Changed?.Invoke();
    }

    public void SetNanoSummary(string text)
    {
        if (!TryUpdateSummary(ref _nanoSummary, text))
        {
            return;
        }

        Changed?.Invoke();
    }

    private bool TryUpdateSummary(ref string field, string text)
    {
        lock (_summaryGate)
        {
            if (field == text)
            {
                return false;
            }

            field = text;
            return true;
        }
    }

    public void Log(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        _lines.Enqueue(line);
        while (_lines.Count > MaxLines && _lines.TryDequeue(out _))
        {
        }

        Changed?.Invoke();
    }

    public void LogEvaluation(string ruleName, bool matched, string message)
    {
        if (!VerboseRuleEvaluations)
        {
            return;
        }

        var flag = matched ? "MATCH" : "ok";
        Log($"{flag} · {ruleName}: {message}");
    }

    public void LogMatch(string ruleName, string monitorId, string summary)
    {
        var line = OutlookWatchLabels.IsNewMailAlert(summary)
            ? summary
            : $"{ruleName}: {summary}";
        Log($"ALERT · {line}");
    }

    public string BuildDisplayText()
    {
        lock (_summaryGate)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Nano Watch — debug");
            sb.AppendLine($"Session: {_sessionSummary}");
            sb.AppendLine($"Engine: {_engineSummary}");
            sb.AppendLine($"Nano: {_nanoSummary}");
            sb.AppendLine(new string('─', 36));
            foreach (var line in _lines)
            {
                sb.AppendLine(line);
            }

            return sb.ToString().TrimEnd();
        }
    }

    public void ClearLog()
    {
        while (_lines.TryDequeue(out _))
        {
        }

        Changed?.Invoke();
    }
}