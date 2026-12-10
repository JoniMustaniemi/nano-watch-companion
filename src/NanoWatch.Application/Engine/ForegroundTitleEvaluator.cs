using System.Runtime.InteropServices;
using System.Text;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Application.Engine;

/// <summary>
/// Matches when the foreground window on the rule's monitor has <see cref="WatchRule.TextPattern"/> in its title.
/// Useful when the browser puts the site or URL in the window caption.
/// </summary>
public sealed class ForegroundTitleEvaluator : IWatchConditionEvaluator
{
    private readonly IMonitorProvider _monitors;

    public ForegroundTitleEvaluator(IMonitorProvider monitors)
    {
        _monitors = monitors;
    }

    public WatchConditionType ConditionType => WatchConditionType.ForegroundTitleContains;

    public Task<WatchEvaluationResult> EvaluateAsync(
        WatchRule rule,
        byte[] captureBytes,
        WatchEvaluationContext context,
        CancellationToken cancellationToken)
    {
        _ = captureBytes;
        _ = context;

        var monitor = _monitors.FindById(rule.MonitorId);
        if (monitor is null)
        {
            return Task.FromResult(WatchEvaluationResult.Fail("Monitor not found."));
        }

        if (!TryGetForegroundTitleOnMonitor(monitor, out var title))
        {
            return Task.FromResult(WatchEvaluationResult.Ok(matched: false, "No foreground window on monitor."));
        }

        if (!RulePatternMatcher.Contains(title, rule.TextPattern, rule.CaseSensitive))
        {
            var preview = title.Length <= 60 ? title : title[..60] + "…";
            return Task.FromResult(WatchEvaluationResult.Ok(matched: false, $"Title: \"{preview}\""));
        }

        return Task.FromResult(WatchEvaluationResult.Ok(matched: true, $"Title matched: {rule.TextPattern}"));
    }

    private static bool TryGetForegroundTitleOnMonitor(MonitorInfo monitor, out string title)
    {
        title = "";
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var rect))
        {
            return false;
        }

        var cx = rect.Left + (rect.Right - rect.Left) / 2;
        var cy = rect.Top + (rect.Bottom - rect.Top) / 2;
        if (cx < monitor.X || cx >= monitor.X + monitor.Width || cy < monitor.Y || cy >= monitor.Y + monitor.Height)
        {
            return false;
        }

        var length = GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return false;
        }

        var sb = new StringBuilder(length + 1);
        _ = GetWindowText(hwnd, sb, sb.Capacity);
        title = sb.ToString();
        return title.Length > 0;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect lpRect);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}