using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using NanoWatch.Domain.Models;
using NanoWatch.Domain.Monitors;
using NanoWatch.Overlay.Win32;

namespace NanoWatch.Overlay;

/// <summary>Top-most layer that draws capture rectangles (separate from the animated border).</summary>
public sealed class CaptureRegionOverlayWindow : Window
{
    private readonly Grid _host = new();
    private IReadOnlyList<CaptureRegionOverlayItem> _hints = Array.Empty<CaptureRegionOverlayItem>();

    public CaptureRegionOverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        IsHitTestVisible = false;
        Content = _host;
        Loaded += (_, _) => RenderHints();
    }

    public void ApplyMonitor(MonitorInfo monitor)
    {
        Left = monitor.X;
        Top = monitor.Y;
        Width = monitor.Width;
        Height = monitor.Height;
    }

    public void SetCaptureSuppressed(bool suppressed)
    {
        Visibility = suppressed ? Visibility.Hidden : Visibility.Visible;
    }

    public void SetHints(IReadOnlyList<CaptureRegionOverlayItem> hints)
    {
        _hints = hints;
        if (IsLoaded)
        {
            RenderHints();
        }
    }

    public void EnableClickThrough()
    {
        void Apply()
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle != IntPtr.Zero)
            {
                NativeMethods.SetClickThrough(handle, enabled: true);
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

    private void RenderHints()
    {
        _host.Children.Clear();
        if (_hints.Count == 0)
        {
            return;
        }

        var mw = Width;
        var mh = Height;
        var dim = new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0));

        foreach (var hint in _hints.Where(h => h.Kind == CaptureRegionOverlayKind.Primary))
        {
            AddBand(dim, 0, 0, mw, hint.Y);
            AddBand(dim, 0, hint.Y + hint.Height, mw, mh - hint.Y - hint.Height);
            AddBand(dim, 0, hint.Y, hint.X, hint.Height);
            AddBand(dim, hint.X + hint.Width, hint.Y, mw - hint.X - hint.Width, hint.Height);
        }

        foreach (var hint in _hints)
        {
            var stroke = hint.Kind switch
            {
                CaptureRegionOverlayKind.Secondary => Color.FromRgb(0xFF, 0x66, 0xFF),
                CaptureRegionOverlayKind.Gate => Color.FromRgb(0xFF, 0xCC, 0x44),
                _ => Color.FromRgb(0x3D, 0xFF, 0x7A),
            };

            _host.Children.Add(new Border
            {
                Width = hint.Width,
                Height = hint.Height,
                Margin = new Thickness(hint.X, hint.Y, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                BorderBrush = new SolidColorBrush(stroke),
                Background = new SolidColorBrush(Color.FromArgb(0x45, stroke.R, stroke.G, stroke.B)),
                BorderThickness = new Thickness(4),
                Child = new TextBlock
                {
                    Text = hint.Label,
                    Margin = new Thickness(4, 2, 4, 0),
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    Background = new SolidColorBrush(Color.FromArgb(0xCC, 0, 0, 0)),
                },
            });
        }
    }

    private void AddBand(Brush brush, double x, double y, double w, double h)
    {
        if (w <= 0 || h <= 0)
        {
            return;
        }

        _host.Children.Insert(0, new Border
        {
            Width = w,
            Height = h,
            Margin = new Thickness(x, y, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Background = brush,
        });
    }
}