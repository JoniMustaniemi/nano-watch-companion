using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Infrastructure.Capture;

public sealed class Win32WindowRegionCapture : IWindowRegionCapture
{
    private const int PwRenderFullContent = 2;

    private static readonly string[] OutlookProcessNames = ["OUTLOOK", "olk"];

    public bool TryCapture(
        MonitorInfo monitor,
        string windowTitleContains,
        NormalizedRect region,
        out byte[] pngBytes)
    {
        pngBytes = Array.Empty<byte>();
        if (string.IsNullOrWhiteSpace(windowTitleContains))
        {
            return false;
        }

        if (!TryFindBestWindowOnMonitor(monitor, windowTitleContains, out var hwnd, out var width, out var height))
        {
            return false;
        }

        if (!TryComputeWindowCrop(region, width, height, out var capX, out var capY, out var capW, out var capH))
        {
            return false;
        }

        using var full = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(full))
        {
            var hdc = g.GetHdc();
            try
            {
                _ = PrintWindow(hwnd, hdc, PwRenderFullContent);
            }
            finally
            {
                g.ReleaseHdc(hdc);
            }
        }

        using var cropped = full.Clone(new Rectangle(capX, capY, capW, capH), full.PixelFormat);
        using var stream = new MemoryStream();
        cropped.Save(stream, ImageFormat.Png);
        pngBytes = stream.ToArray();
        return pngBytes.Length > 0;
    }

    public bool TryGetRegionOnMonitor(
        MonitorInfo monitor,
        string? windowTitleContains,
        NormalizedRect region,
        NormalizedRect screenFallback,
        out int x,
        out int y,
        out int width,
        out int height)
    {
        x = y = width = height = 0;
        if (region is not { Width: > 0, Height: > 0 })
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(windowTitleContains))
        {
            (x, y, width, height) = region.ToPixels(monitor.Width, monitor.Height);
            return width > 0 && height > 0;
        }

        if (TryFindBestWindowOnMonitor(monitor, windowTitleContains, out var hwnd, out var windowW, out var windowH)
            && TryComputeWindowCrop(region, windowW, windowH, out var capX, out var capY, out var capW, out var capH)
            && GetWindowRect(hwnd, out var windowRect))
        {
            x = windowRect.Left - monitor.X + capX;
            y = windowRect.Top - monitor.Y + capY;
            width = capW;
            height = capH;
            return width > 0 && height > 0;
        }

        var onScreen = screenFallback is { Width: > 0, Height: > 0 } ? screenFallback : region;
        (x, y, width, height) = onScreen.ToPixels(monitor.Width, monitor.Height);
        return width > 0 && height > 0;
    }

    private static bool TryComputeWindowCrop(
        NormalizedRect region,
        int windowWidth,
        int windowHeight,
        out int capX,
        out int capY,
        out int capW,
        out int capH)
    {
        capX = (int)Math.Round(region.X * windowWidth);
        capY = (int)Math.Round(region.Y * windowHeight);
        capW = Math.Max(1, (int)Math.Round(region.Width * windowWidth));
        capH = Math.Max(1, (int)Math.Round(region.Height * windowHeight));

        if (capX + capW > windowWidth)
        {
            capW = windowWidth - capX;
        }

        if (capY + capH > windowHeight)
        {
            capH = windowHeight - capY;
        }

        return capW > 0 && capH > 0;
    }

    private static bool TryFindBestWindowOnMonitor(
        MonitorInfo monitor,
        string titlePatterns,
        out IntPtr bestHwnd,
        out int width,
        out int height)
    {
        bestHwnd = IntPtr.Zero;
        width = 0;
        height = 0;
        var candidate = new WindowCandidate();

        ConsiderProcessWindows(monitor, titlePatterns, candidate);
        EnumWindows((hwnd, _) =>
        {
            ConsiderWindow(monitor, titlePatterns, hwnd, requireTitleMatch: true, candidate);
            return true;
        }, IntPtr.Zero);

        if (candidate.Hwnd == IntPtr.Zero)
        {
            return false;
        }

        bestHwnd = candidate.Hwnd;
        width = candidate.Width;
        height = candidate.Height;
        return true;
    }

    private static void ConsiderProcessWindows(MonitorInfo monitor, string titlePatterns, WindowCandidate candidate)
    {
        foreach (var processName in OutlookProcessNames)
        {
            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(processName);
            }
            catch
            {
                continue;
            }

            foreach (var process in processes)
            {
                try
                {
                    var hwnd = process.MainWindowHandle;
                    if (hwnd == IntPtr.Zero)
                    {
                        continue;
                    }

                    ConsiderWindow(monitor, titlePatterns, hwnd, requireTitleMatch: false, candidate);
                }
                finally
                {
                    process.Dispose();
                }
            }
        }
    }

    private static void ConsiderWindow(
        MonitorInfo monitor,
        string titlePatterns,
        IntPtr hwnd,
        bool requireTitleMatch,
        WindowCandidate candidate)
    {
        if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd) || IsIconic(hwnd))
        {
            return;
        }

        if (!GetWindowRect(hwnd, out var rect))
        {
            return;
        }

        var overlap = IntersectionArea(rect, monitor);
        if (overlap <= 0)
        {
            return;
        }

        var w = rect.Right - rect.Left;
        var h = rect.Bottom - rect.Top;
        if (w < 200 || h < 200)
        {
            return;
        }

        var title = GetWindowTitle(hwnd);
        if (requireTitleMatch && !TitleMatches(title, titlePatterns))
        {
            return;
        }

        if (!requireTitleMatch && !string.IsNullOrEmpty(title) && !TitleMatches(title, titlePatterns))
        {
            // Process main window with unrelated title — skip (e.g. wrong app).
            var likelyOutlook = title.Contains("Outlook", StringComparison.OrdinalIgnoreCase)
                || title.Contains("Postilaatikko", StringComparison.OrdinalIgnoreCase)
                || title.Contains("Posti", StringComparison.OrdinalIgnoreCase)
                || title.Contains("Saapuneet", StringComparison.OrdinalIgnoreCase)
                || title.Contains("Inbox", StringComparison.OrdinalIgnoreCase)
                || title.Contains("Mail", StringComparison.OrdinalIgnoreCase);
            if (!likelyOutlook)
            {
                return;
            }
        }

        if (overlap > candidate.Overlap)
        {
            candidate.Hwnd = hwnd;
            candidate.Width = w;
            candidate.Height = h;
            candidate.Overlap = overlap;
        }
    }

    private static string GetWindowTitle(IntPtr hwnd)
    {
        var length = GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return "";
        }

        var sb = new StringBuilder(length + 1);
        _ = GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static bool TitleMatches(string title, string patterns)
    {
        if (string.IsNullOrWhiteSpace(patterns))
        {
            return false;
        }

        if (string.IsNullOrEmpty(title))
        {
            return false;
        }

        foreach (var part in patterns.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (title.Contains(part, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static int IntersectionArea(NativeRect window, MonitorInfo monitor)
    {
        var left = Math.Max(window.Left, monitor.X);
        var top = Math.Max(window.Top, monitor.Y);
        var right = Math.Min(window.Right, monitor.X + monitor.Width);
        var bottom = Math.Min(window.Bottom, monitor.Y + monitor.Height);
        if (right <= left || bottom <= top)
        {
            return 0;
        }

        return (right - left) * (bottom - top);
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect lpRect);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hbc, int nFlags);

    private sealed class WindowCandidate
    {
        public IntPtr Hwnd;
        public int Width;
        public int Height;
        public int Overlap;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}