using System.Windows;

using PostIt.Wpf.ViewModels;
using System.Windows.Threading;

namespace PostIt.Wpf;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _dayTimer = new() { Interval = TimeSpan.FromMinutes(1) };

    public MainWindow()
    {
        InitializeComponent();
        _dayTimer.Tick += (_, _) => RefreshToday();
        _dayTimer.Start();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        RefreshToday();
    }

    protected override void OnClosed(EventArgs e)
    {
        _dayTimer.Stop();
        base.OnClosed(e);
    }

    private void RefreshToday() => (DataContext as MainViewModel)?.RefreshToday();
}
