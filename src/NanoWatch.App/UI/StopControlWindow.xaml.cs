using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using NanoWatch.App.Win32;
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

        ScreenPlacement.PlaceBottomLeftOfWorkingArea(this, _anchorMonitor);
        TopmostWindowHelper.Raise(this);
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

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        TopmostWindowHelper.Raise(this);
        EnsurePlaced();
    }
}