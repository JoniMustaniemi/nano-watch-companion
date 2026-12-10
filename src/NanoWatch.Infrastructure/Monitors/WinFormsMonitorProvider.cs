using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.Infrastructure.Monitors;

public sealed class WinFormsMonitorProvider : IMonitorProvider
{
    public IReadOnlyList<MonitorInfo> List()
    {
        return Screen.AllScreens
            .Select(ToMonitorInfo)
            .OrderByDescending(m => m.IsPrimary)
            .ThenBy(m => m.X)
            .ToList();
    }

    public MonitorInfo? FindById(string monitorId) =>
        List().FirstOrDefault(m => m.Id == monitorId);

    public static Rectangle GetWorkingArea(MonitorInfo monitor)
    {
        var screen = Screen.AllScreens.FirstOrDefault(s =>
            s.Bounds.X == monitor.X
            && s.Bounds.Y == monitor.Y
            && s.Bounds.Width == monitor.Width
            && s.Bounds.Height == monitor.Height);
        return screen?.WorkingArea ?? new Rectangle(monitor.X, monitor.Y, monitor.Width, monitor.Height);
    }

    private static MonitorInfo ToMonitorInfo(Screen screen)
    {
        var bounds = screen.Bounds;
        var name = string.IsNullOrWhiteSpace(screen.DeviceName)
            ? "Display"
            : screen.DeviceName.Trim();
        var id = BuildStableId(name, bounds);
        var label = screen.Primary ? $"{name} (primary)" : name;
        return new MonitorInfo(id, label, bounds.X, bounds.Y, bounds.Width, bounds.Height, screen.Primary);
    }

    private static string BuildStableId(string deviceName, Rectangle bounds)
    {
        var raw = $"{deviceName}|{bounds.Width}x{bounds.Height}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash)[..16].ToLowerInvariant();
    }
}