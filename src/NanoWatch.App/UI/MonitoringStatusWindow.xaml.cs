using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using NanoWatch.App.Win32;
using NanoWatch.Application.Rules;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.App.UI;

public partial class MonitoringStatusWindow : Window
{
    private static readonly SolidColorBrush LabelBrush = new(System.Windows.Media.Color.FromRgb(0xC8, 0xE4, 0xE0));
    private static readonly SolidColorBrush SeparatorBrush =
        new(System.Windows.Media.Color.FromArgb(0x88, 0xC8, 0xE4, 0xE0));
    private static readonly System.Windows.Media.FontFamily LabelFont =
        new("Segoe UI Variable Text, Segoe UI, Inter, Arial, sans-serif");

    private MonitorInfo? _anchorMonitor;

    public event Action<string>? CaptureRegionsPreviewRequested;

    public MonitoringStatusWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => EnsurePlaced();
        ContentRendered += (_, _) => EnsurePlaced();
    }

    public void SetActive(bool visible, MonitorInfo? anchorMonitor, IReadOnlyList<MonitoringLabelItem>? items)
    {
        _anchorMonitor = anchorMonitor;

        if (!visible || items is null || items.Count == 0)
        {
            Hide();
            MonitoringHost.Children.Clear();
            return;
        }

        RebuildLabels(items);
        if (!IsVisible)
        {
            Show();
        }

        EnsurePlaced();
    }

    private void RebuildLabels(IReadOnlyList<MonitoringLabelItem> items)
    {
        MonitoringHost.Children.Clear();
        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0)
            {
                MonitoringHost.Children.Add(new TextBlock
                {
                    Text = "  ·  ",
                    FontFamily = LabelFont,
                    FontSize = 10.5,
                    Foreground = SeparatorBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false,
                });
            }

            var item = items[i];
            var label = new TextBlock
            {
                Text = item.Label,
                FontFamily = LabelFont,
                FontSize = 10.5,
                Foreground = LabelBrush,
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
            };
            TextOptions.SetTextFormattingMode(label, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(label, TextRenderingMode.ClearType);
            var ruleId = item.RuleId;
            label.MouseLeftButtonUp += (_, e) =>
            {
                CaptureRegionsPreviewRequested?.Invoke(ruleId);
                e.Handled = true;
            };
            MonitoringHost.Children.Add(label);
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

        ScreenPlacement.PlaceBottomLeftOfMonitor(this, _anchorMonitor, leftInsetPhysical: 10);
        TopmostWindowHelper.Raise(this);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        TopmostWindowHelper.Raise(this);
        EnsurePlaced();
    }
}