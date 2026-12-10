using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using NanoWatch.Domain.Monitors;
using NanoWatch.Overlay.Win32;

namespace NanoWatch.Overlay;

public partial class BorderOverlayWindow : Window
{
    private readonly List<Storyboard> _storyboards = new();
    private RotateTransform? _sweepOuterRotate;
    private RotateTransform? _sweepInnerRotate;
    private readonly TranslateTransform _runnerTopX = new();
    private readonly TranslateTransform _runnerBottomX = new();
    private readonly TranslateTransform _runnerLeftY = new();
    private readonly TranslateTransform _runnerRightY = new();

    private bool _showLabelPreference = true;
    private const double DashOuterPeriod = 188;
    private const double DashInnerPeriod = 211;

    public BorderOverlayWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        PrepareSweepBorder(SweepOuter, ref _sweepOuterRotate);
        PrepareSweepBorder(SweepInner, ref _sweepInnerRotate);
        PrepareRunners();
        PrepareTickBands();
    }

    private void PrepareSweepBorder(System.Windows.Controls.Border border, ref RotateTransform? rotateSlot)
    {
        if (border.BorderBrush is not LinearGradientBrush source)
        {
            return;
        }

        var brush = source.Clone();
        rotateSlot = new RotateTransform(0, 0.5, 0.5);
        brush.RelativeTransform = rotateSlot;
        border.BorderBrush = brush;
    }

    private void PrepareRunners()
    {
        RunnerTop.Background = CreateRunnerBrush(_runnerTopX, isHorizontal: true);
        RunnerBottom.Background = CreateRunnerBrush(_runnerBottomX, isHorizontal: true);
        RunnerLeft.Background = CreateRunnerBrush(_runnerLeftY, isHorizontal: false);
        RunnerRight.Background = CreateRunnerBrush(_runnerRightY, isHorizontal: false);
    }

    private static LinearGradientBrush CreateRunnerBrush(TranslateTransform transform, bool isHorizontal)
    {
        var brush = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.RelativeToBoundingBox,
            StartPoint = isHorizontal ? new Point(0, 0.5) : new Point(0.5, 0),
            EndPoint = isHorizontal ? new Point(1, 0.5) : new Point(0.5, 1),
            SpreadMethod = GradientSpreadMethod.Repeat,
            RelativeTransform = transform,
        };
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0x2E, 0xE6, 0xDA), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0x90, 0x2E, 0xE6, 0xDA), 0.06));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 0.08));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xC0, 0x5B, 0xFF, 0xE8), 0.10));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0x2E, 0xE6, 0xDA), 0.18));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0x10, 0x18, 0x20), 0.35));
        return brush;
    }

    private void PrepareTickBands()
    {
        TickTop.Fill = CreateTickFill(horizontal: true);
        TickBottom.Fill = CreateTickFill(horizontal: true);
        TickLeft.Fill = CreateTickFill(horizontal: false);
        TickRight.Fill = CreateTickFill(horizontal: false);
    }

    private static Brush CreateTickFill(bool horizontal)
    {
        var visual = new System.Windows.Controls.Canvas
        {
            Width = horizontal ? 16 : 1,
            Height = horizontal ? 1 : 16,
        };

        if (horizontal)
        {
            visual.Children.Add(new System.Windows.Shapes.Rectangle
            {
                Width = 1,
                Height = 8,
                Fill = new SolidColorBrush(Color.FromArgb(0xAA, 0x5B, 0xFF, 0xE8)),
            });
            visual.Children.Add(new System.Windows.Shapes.Rectangle
            {
                Width = 1,
                Height = 5,
                Margin = new Thickness(8, 2, 0, 0),
                Fill = new SolidColorBrush(Color.FromArgb(0x66, 0x2E, 0xE6, 0xDA)),
            });
        }
        else
        {
            visual.Children.Add(new System.Windows.Shapes.Rectangle
            {
                Width = 8,
                Height = 1,
                Fill = new SolidColorBrush(Color.FromArgb(0xAA, 0x5B, 0xFF, 0xE8)),
            });
            visual.Children.Add(new System.Windows.Shapes.Rectangle
            {
                Width = 5,
                Height = 1,
                Margin = new Thickness(2, 8, 0, 0),
                Fill = new SolidColorBrush(Color.FromArgb(0x66, 0x2E, 0xE6, 0xDA)),
            });
        }

        return new VisualBrush(visual)
        {
            TileMode = TileMode.Tile,
            Viewport = horizontal ? new Rect(0, 0, 16, 1) : new Rect(0, 0, 1, 16),
            ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = horizontal ? new Rect(0, 0, 16, 1) : new Rect(0, 0, 1, 16),
            ViewboxUnits = BrushMappingMode.Absolute,
        };
    }

    public void ApplyMonitor(MonitorInfo monitor)
    {
        Left = monitor.X;
        Top = monitor.Y;
        Width = monitor.Width;
        Height = monitor.Height;
    }

    private bool _labelSuppressed;

    public void SetLabelSuppressed(bool suppressed)
    {
        _labelSuppressed = suppressed;
        ApplyLabelVisibility();
    }

    public void SetVisualState(OverlayVisualState state, bool showLabel)
    {
        _showLabelPreference = showLabel;
        ApplyLabelVisibility();
        var boost = state == OverlayVisualState.Setup ? 1.15 : 1.0;
        SweepOuter.Opacity = 0.85 * boost;
        DashOuter.Opacity = 0.9 * boost;
        ScanBeam.Opacity = state == OverlayVisualState.Setup ? 0.18 : 0.12;
    }

    private void ApplyLabelVisibility()
    {
        var show = _showLabelPreference && !_labelSuppressed;
        LabelChrome.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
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
        if (_storyboards.Count > 0)
        {
            return;
        }

        if (_sweepOuterRotate is not null)
        {
            _storyboards.Add(RunForever(new DoubleAnimation(0, 360, TimeSpan.FromSeconds(9)), _sweepOuterRotate, RotateTransform.AngleProperty));
            _storyboards.Add(RunForever(new DoubleAnimation(360, 0, TimeSpan.FromSeconds(14)), _sweepInnerRotate!, RotateTransform.AngleProperty));
        }

        _storyboards.Add(RunForever(new DoubleAnimation(0, DashOuterPeriod, TimeSpan.FromSeconds(7)), DashOuter, Shape.StrokeDashOffsetProperty));
        _storyboards.Add(RunForever(new DoubleAnimation(DashInnerPeriod, 0, TimeSpan.FromSeconds(4.5)), DashInner, Shape.StrokeDashOffsetProperty));
        _storyboards.Add(RunForever(new DoubleAnimation(0, 15, TimeSpan.FromSeconds(3)), MicroRing, Shape.StrokeDashOffsetProperty));

        _storyboards.Add(RunForever(new DoubleAnimation(-0.4, 1.4, TimeSpan.FromSeconds(2.8)), _runnerTopX, TranslateTransform.XProperty));
        _storyboards.Add(RunForever(new DoubleAnimation(1.4, -0.4, TimeSpan.FromSeconds(3.2)), _runnerBottomX, TranslateTransform.XProperty));
        _storyboards.Add(RunForever(new DoubleAnimation(-0.4, 1.4, TimeSpan.FromSeconds(3.6)), _runnerLeftY, TranslateTransform.YProperty));
        _storyboards.Add(RunForever(new DoubleAnimation(1.4, -0.4, TimeSpan.FromSeconds(2.6)), _runnerRightY, TranslateTransform.YProperty));

        var scan = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(11));
        Storyboard.SetTarget(scan, ScanBeam);
        Storyboard.SetTargetProperty(scan, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
        var scanBoard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
        if (ScanBeam.RenderTransform is not TranslateTransform scanTransform)
        {
            scanTransform = new TranslateTransform();
            ScanBeam.RenderTransform = scanTransform;
        }

        scan.From = -120;
        scan.To = ActualHeight + 40;
        scanBoard.Children.Add(scan);
        scanBoard.Begin();
        _storyboards.Add(scanBoard);

        StatusDot.Opacity = 1;

        var pulseBoard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true };
        pulseBoard.Children.Add(MakeTween(BloomRect, UIElement.OpacityProperty, 0.5, 0.95, 2.6));
        pulseBoard.Children.Add(MakeTween(TickTop, UIElement.OpacityProperty, 0.25, 0.55, 2.2));
        pulseBoard.Children.Add(MakeTween(TickBottom, UIElement.OpacityProperty, 0.3, 0.6, 2.9));
        pulseBoard.Begin();
        _storyboards.Add(pulseBoard);
    }

    private static DoubleAnimation MakeTween(UIElement target, DependencyProperty property, double from, double to, double seconds)
    {
        var anim = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };
        Storyboard.SetTarget(anim, target);
        Storyboard.SetTargetProperty(anim, new PropertyPath(property));
        return anim;
    }

    private static Storyboard RunForever(DoubleAnimation anim, DependencyObject target, DependencyProperty property)
    {
        anim.RepeatBehavior = RepeatBehavior.Forever;
        var board = new Storyboard();
        Storyboard.SetTarget(anim, target);
        Storyboard.SetTargetProperty(anim, new PropertyPath(property));
        board.Children.Add(anim);
        board.Begin();
        return board;
    }

    public void StopAnimation()
    {
        foreach (var board in _storyboards)
        {
            board.Stop();
        }

        _storyboards.Clear();
        DashOuter.StrokeDashOffset = 0;
        DashInner.StrokeDashOffset = 0;
        MicroRing.StrokeDashOffset = 0;
        if (_sweepOuterRotate is not null)
        {
            _sweepOuterRotate.Angle = 0;
        }

        if (_sweepInnerRotate is not null)
        {
            _sweepInnerRotate.Angle = 0;
        }

        StatusDot.Opacity = 1;
        BloomRect.Opacity = 1;
    }
}

public enum OverlayVisualState
{
    Watching,
    Setup,
}