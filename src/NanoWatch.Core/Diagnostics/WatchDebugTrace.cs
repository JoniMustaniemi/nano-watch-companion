using System.Collections.Concurrent;
using System.Text;
using NanoWatch.Core.Engine;

namespace NanoWatch.Core.Diagnostics;

public sealed class WatchDebugTrace
{
    public static WatchDebugTrace Instance { get; } = new();

    private readonly ConcurrentQueue<string> _lines = new();
    private readonly object _summaryGate = new();
    private string _sessionSummary = "Idle";
    private string _engineSummary = "stopped";
    private string _nanoSummary = "local-only";

    public event Action? Changed;

    public int MaxLines { get; set; } = 80;

    private WatchDebugTrace()
    {
    }

    public void SetSessionSummary(string text)
    {
        lock (_summaryGate)
        {
            _sessionSummary = text;
        }

        Changed?.Invoke();
    }

    public void SetEngineSummary(string text)
    {
        lock (_summaryGate)
        {
            _engineSummary = text;
        }

        Changed?.Invoke();
    }

    public void SetNanoSummary(string text)
    {
        lock (_summaryGate)
        {
            _nanoSummary = text;
        }

        Changed?.Invoke();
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

    public void LogEvaluation(string ruleName, WatchEvaluationResult result)
    {
        var flag = result.Matched ? "MATCH" : "ok";
        Log($"{flag} · {ruleName}: {result.Message}");
    }

    public void LogMatch(WatchMatchEvent match)
    {
        Log($">>> FIRED · {match.RuleName} on {match.MonitorId}: {match.Summary}");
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