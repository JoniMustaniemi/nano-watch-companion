using System.Windows;
using NanoWatch.Domain.Abstractions;

namespace NanoWatch.App.UI;

public partial class DebugWindow : Window
{
    private readonly IWatchDiagnostics _diagnostics;

    public DebugWindow(IWatchDiagnostics diagnostics)
    {
        _diagnostics = diagnostics;
        InitializeComponent();
        Left = SystemParameters.WorkArea.Right - Width - 16;
        Top = SystemParameters.WorkArea.Top + 16;
        Refresh();
        _diagnostics.Changed += OnTraceChanged;
        Closed += (_, _) => _diagnostics.Changed -= OnTraceChanged;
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
        var text = _diagnostics.BuildDisplayText();
        if (LogBox.Text == text)
        {
            return;
        }

        LogBox.Text = text;
        LogBox.ScrollToEnd();
    }
}