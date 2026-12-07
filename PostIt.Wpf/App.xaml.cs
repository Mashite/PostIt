using System.Windows;
using PostIt.Wpf.Services;
using PostIt.Wpf.ViewModels;

namespace PostIt.Wpf;

public partial class App : Application
{
    private readonly IStudyPlanStore? _store;

    public App()
    {
    }

    public App(IStudyPlanStore store)
    {
        _store = store;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new MainWindow
        {
            DataContext = new MainViewModel(_store ?? new JsonStudyPlanStore())
        };
        window.Show();
    }
}
