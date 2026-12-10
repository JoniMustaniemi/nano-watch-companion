using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using NanoWatch.Core.Monitors;
using NanoWatch.Overlay.Win32;

namespace NanoWatch.Overlay;

public partial class BorderOverlayWindow : Window
{
    private readonly DispatcherTimer _animationTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private double _phase;
    private RotateTransform? _rotate;

    public BorderOverlayWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        _animationTimer.Tick += (_, _) => AdvanceAnimation();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (GlowBorder.BorderBrush is LinearGradientBrush source)
        {
            var brush = source.Clone();
            brush.RelativeTransform = _rotate = new RotateTransform(0, 0.5, 0.5);
            GlowBorder.BorderBrush = brush;
        }
    }

    public void ApplyMonitor(MonitorInfo monitor)
    {
        Left = monitor.X;
        Top = monitor.Y;
        Width = monitor.Width;
        Height = monitor.Height;
    }

    public void SetVisualState(OverlayVisualState state, bool showLabel)
    {
        NanoLabel.Visibility = showLabel ? Visibility.Visible : Visibility.Collapsed;
        GlowBorder.BorderThickness = state == OverlayVisualState.Setup
            ? new Thickness(4)
            : new Thickness(3);
        GlowBorder.Opacity = state == OverlayVisualState.Setup ? 1.0 : 0.95;
    }

    public void SetClickThrough(bool enabled)
    {
        void Apply()
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle != IntPtr.Zero)
            {
                NativeMethods.SetClickThrough(handle, enabled);
            }
        }

        if (new WindowInteropHelper(this).Handle == IntPtr.Zero)
        {
            SourceInitialized += (_, _) => Apply();
        }
        else
        {
            Apply();
        }
    }

    public void StartAnimation()
    {
        if (!_animationTimer.IsEnabled)
        {
            _animationTimer.Start();
        }
    }

    public void StopAnimation()
    {
        _animationTimer.Stop();
        _phase = 0;
        if (_rotate is not null)
        {
            _rotate.Angle = 0;
        }
    }

    private void AdvanceAnimation()
    {
        if (_rotate is null)
        {
            return;
        }

        _phase += 0.6;
        if (_phase >= 360)
        {
            _phase -= 360;
        }

        _rotate.Angle = _phase;
    }
}

public enum OverlayVisualState
{
    Watching,
    Setup,
}
