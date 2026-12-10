using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;
using NanoWatch.Domain.Monitors;
using NanoWatch.Infrastructure.Monitors;

namespace NanoWatch.App.UI;

internal static class ScreenPlacement
{
    public static void PlaceBottomLeftOfWorkingArea(Window window, MonitorInfo? anchorMonitor)
    {
        var area = anchorMonitor is not null
            ? WinFormsMonitorProvider.GetWorkingArea(anchorMonitor)
            : Screen.PrimaryScreen?.WorkingArea
              ?? new System.Drawing.Rectangle(
                  0,
                  0,
                  (int)SystemParameters.PrimaryScreenWidth,
                  (int)SystemParameters.PrimaryScreenHeight);

        PlaceBottomLeft(window, area.Left, area.Bottom);
    }

    public static void PlaceBottomLeftOfMonitor(Window window, MonitorInfo? anchorMonitor, int leftInsetPhysical = 0)
    {
        int physicalLeft;
        int physicalBottom;
        if (anchorMonitor is not null)
        {
            physicalLeft = anchorMonitor.X + leftInsetPhysical;
            physicalBottom = anchorMonitor.Y + anchorMonitor.Height;
        }
        else
        {
            var bounds = Screen.PrimaryScreen?.Bounds
                ?? new System.Drawing.Rectangle(
                    0,
                    0,
                    (int)SystemParameters.PrimaryScreenWidth,
                    (int)SystemParameters.PrimaryScreenHeight);
            physicalLeft = bounds.Left + leftInsetPhysical;
            physicalBottom = bounds.Bottom;
        }

        PlaceBottomLeft(window, physicalLeft, physicalBottom);
    }

    public static void PlaceBottomRightOfMonitor(Window window, MonitorInfo? anchorMonitor)
    {
        int physicalRight;
        int physicalBottom;
        int monitorWidth;
        if (anchorMonitor is not null)
        {
            physicalRight = anchorMonitor.X + anchorMonitor.Width;
            physicalBottom = anchorMonitor.Y + anchorMonitor.Height;
            monitorWidth = anchorMonitor.Width;
        }
        else
        {
            var bounds = Screen.PrimaryScreen?.Bounds
                ?? new System.Drawing.Rectangle(
                    0,
                    0,
                    (int)SystemParameters.PrimaryScreenWidth,
                    (int)SystemParameters.PrimaryScreenHeight);
            physicalRight = bounds.Right;
            physicalBottom = bounds.Bottom;
            monitorWidth = bounds.Width;
        }

        var rightInset = Math.Max(14, (int)Math.Round(monitorWidth * 0.045));
        PlaceBottomRight(window, physicalRight - rightInset, physicalBottom);
    }

    private static void PlaceBottomLeft(Window window, int physicalLeft, int physicalBottom)
    {
        window.UpdateLayout();
        var height = window.ActualHeight;
        if (height < 1)
        {
            return;
        }

        if (PresentationSource.FromVisual(window) is { } source)
        {
            var toDip = source.CompositionTarget.TransformFromDevice;
            var bottomLeft = toDip.Transform(new System.Windows.Point(physicalLeft, physicalBottom));
            window.Left = bottomLeft.X;
            window.Top = bottomLeft.Y - height;
            return;
        }

        window.Left = physicalLeft;
        window.Top = physicalBottom - height;
    }

    private static void PlaceBottomRight(Window window, int physicalRight, int physicalBottom)
    {
        window.UpdateLayout();
        var width = window.ActualWidth;
        var height = window.ActualHeight;
        if (width < 1 || height < 1)
        {
            return;
        }

        if (PresentationSource.FromVisual(window) is { } source)
        {
            var toDip = source.CompositionTarget.TransformFromDevice;
            var bottomRight = toDip.Transform(new System.Windows.Point(physicalRight, physicalBottom));
            window.Left = bottomRight.X - width;
            window.Top = bottomRight.Y - height;
            return;
        }

        window.Left = physicalRight - width;
        window.Top = physicalBottom - height;
    }
}