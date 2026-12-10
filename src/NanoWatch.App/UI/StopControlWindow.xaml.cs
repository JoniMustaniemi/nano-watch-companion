using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using NanoWatch.Domain.Monitors;
using NanoWatch.Infrastructure.Monitors;

namespace NanoWatch.App.UI;

public partial class StopControlWindow : Window
{
    private MonitorInfo? _anchorMonitor;

    public event Action? StopConfirmed;

    public StopControlWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => EnsurePlaced();
        ContentRendered += (_, _) => EnsurePlaced();
    }

    public void SetActive(bool watching, MonitorInfo? anchorMonitor)
    {
        _anchorMonitor = anchorMonitor;

        if (watching)
        {
            CollapseConfirm();
            if (!IsVisible)
            {
                Show();
            }

            EnsurePlaced();
        }
        else
        {
            Hide();
            CollapseConfirm();
        }
    }

    private void EnsurePlaced()
    {
        UpdateLayout();
        if (ActualWidth < 1 || ActualHeight < 1)
        {
            Dispatcher.BeginInvoke(EnsurePlaced, DispatcherPriority.Loaded);
            return;
        }

        PlaceBottomLeft();
        RaiseTopmost();
    }

    private void PlaceBottomLeft()
    {
        var area = _anchorMonitor is not null
            ? WinFormsMonitorProvider.GetWorkingArea(_anchorMonitor)
            : System.Windows.Forms.Screen.PrimaryScreen?.WorkingArea
              ?? new System.Drawing.Rectangle(0, 0, (int)SystemParameters.PrimaryScreenWidth, (int)SystemParameters.PrimaryScreenHeight);

        Left = area.Left;
        Top = area.Top + area.Height - ActualHeight;
    }

    private void OnStopClick(object sender, RoutedEventArgs e)
    {
        ConfirmShell.Visibility = Visibility.Visible;
        StopButton.Visibility = Visibility.Collapsed;
        EnsurePlaced();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => CollapseConfirm();

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        CollapseConfirm();
        StopConfirmed?.Invoke();
    }

    private void CollapseConfirm()
    {
        ConfirmShell.Visibility = Visibility.Collapsed;
        StopButton.Visibility = Visibility.Visible;
        if (IsVisible)
        {
            EnsurePlaced();
        }
    }

    private void RaiseTopmost()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle != IntPtr.Zero)
        {
            _ = SetWindowPos(handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        RaiseTopmost();
    }

    private const int SWP_NOMOVE = 0x0002;
    private const int SWP_NOSIZE = 0x0001;
    private const int SWP_NOACTIVATE = 0x0010;
    private static readonly IntPtr HWND_TOPMOST = new(-1);

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true, EntryPoint = "SetWindowPos")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
}