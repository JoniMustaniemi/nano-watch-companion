using System.Windows;
using NanoWatch.Core.Diagnostics;

namespace NanoWatch.App.UI;

public partial class DebugWindow : Window
{
    public DebugWindow()
    {
        InitializeComponent();
        Left = SystemParameters.WorkArea.Right - Width - 16;
        Top = SystemParameters.WorkArea.Top + 16;
        Refresh();
        WatchDebugTrace.Instance.Changed += OnTraceChanged;
        Closed += (_, _) => WatchDebugTrace.Instance.Changed -= OnTraceChanged;
    }

    private void OnTraceChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(Refresh);
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        var text = WatchDebugTrace.Instance.BuildDisplayText();
        if (LogBox.Text == text)
        {
            return;
        }

        LogBox.Text = text;
        LogBox.ScrollToEnd();
    }
}