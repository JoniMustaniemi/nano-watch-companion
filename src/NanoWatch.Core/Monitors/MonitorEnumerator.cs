using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace NanoWatch.Core.Monitors;

public static class MonitorEnumerator
{
    public static IReadOnlyList<MonitorInfo> List()
    {
        return Screen.AllScreens
            .Select(ToMonitorInfo)
            .OrderByDescending(m => m.IsPrimary)
            .ThenBy(m => m.X)
            .ToList();
    }

    public static MonitorInfo? FindById(string monitorId)
    {
        return List().FirstOrDefault(m => m.Id == monitorId);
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
