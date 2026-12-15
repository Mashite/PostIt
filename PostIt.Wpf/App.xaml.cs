using System.Windows;
using System.IO;
using System.Text.Json;
using PostIt.Wpf.Services;
using PostIt.Wpf.ViewModels;
using PostIt.Wpf.Views;

namespace PostIt.Wpf;

public partial class App : Application
{
    private readonly IStudyPlanStore? _store;
    private readonly ReviewStore? _reviews;

    public App()
    {
    }

    public App(IStudyPlanStore store, ReviewStore? reviews = null)
    {
        _store = store;
        _reviews = reviews;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var board = new MainViewModel(_store ?? new JsonStudyPlanStore());
            var window = new MainWindow
            {
                DataContext = board
            };
            window.Show();
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PostIt");
            new QuickReviewWindow(_reviews ?? new ReviewStore(directory), board.ReviewTopics()) { Owner = window }.ShowDialog();
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException)
        {
            MessageBox.Show($"PostIt could not open the saved study plan.\n\n{error.Message}",
                "Study plan unavailable", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
