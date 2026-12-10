using System.Windows;
using System.Windows.Controls;
using NanoWatch.Domain.Monitors;

namespace NanoWatch.App.UI;

public partial class MonitorPickerWindow : Window
{
    private readonly Dictionary<string, System.Windows.Controls.CheckBox> _boxes =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> SelectedMonitorIds =>
        _boxes.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();

    public MonitorPickerWindow(IReadOnlyList<MonitorInfo> monitors, IEnumerable<string> preselected)
    {
        InitializeComponent();
        var selected = new HashSet<string>(preselected, StringComparer.OrdinalIgnoreCase);
        foreach (var monitor in monitors)
        {
            var box = new System.Windows.Controls.CheckBox
            {
                Content = $"{monitor.DisplayName} — {monitor.Width}×{monitor.Height}",
                IsChecked = selected.Contains(monitor.Id),
                Margin = new Thickness(0, 0, 0, 8),
            };
            _boxes[monitor.Id] = box;
            MonitorList.Children.Add(box);
        }
    }

    private void OnStartClick(object sender, RoutedEventArgs e)
    {
        if (SelectedMonitorIds.Count == 0)
        {
            System.Windows.MessageBox.Show(
                "Pick at least one monitor.",
                "Nano Watch",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        DialogResult = true;
    }
}
