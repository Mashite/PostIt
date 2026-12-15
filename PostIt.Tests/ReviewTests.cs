using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using PostIt.Wpf.Models;
using PostIt.Wpf.Services;
using PostIt.Wpf.ViewModels;
using PostIt.Wpf.Views;

internal static class ReviewTests
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        Console.WriteLine("PASS " + message);
    }

    private static T Control<T>(Window window, string name) => (T)window.FindName(name);
    private static string Label(Window window, string name) => Control<TextBlock>(window, name).Text;
    private static void Click(Window window, string name)
    {
        var button = Control<Button>(window, name);
        if (!button.IsEnabled || button.Visibility != Visibility.Visible) throw new Exception(name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    public static void VerifyBoard(IStudyPlanStore store, string directory)
    {
        var topics = new MainViewModel(store).ReviewTopics();
        var reviews = new ReviewStore(directory);
        var topic = topics.FirstOrDefault(t => t.Status is TopicStatus.Completed or TopicStatus.NeedReview);
        if (topic != null)
            File.WriteAllText(reviews.BankPath, JsonSerializer.Serialize(new[] {
                new ReviewQuestion("sample", topic.Id.ToString(), "Prompt", "Answer") }));
        var app = new PostIt.Wpf.App(store, reviews);
        app.InitializeComponent();
        var returned = false;
        app.Startup += (_, _) => app.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            var window = app.Windows.OfType<QuickReviewWindow>().Single();
            if (topic != null)
            {
                Click(window, "Primary");
                Click(window, "Again");
            }
            Click(window, "ContinueButton");
            returned = app.MainWindow is PostIt.Wpf.MainWindow { IsVisible: true };
            app.MainWindow.Close();
        }));
        app.Run();
        Check(returned, "Startup review closes back to the study board");
    }

    public static void Run(string directory)
    {
        var store = new ReviewStore(directory);
        ReviewTopic[] topics = [new(Guid.NewGuid(), "A", TopicStatus.Completed),
            new(Guid.NewGuid(), "B", TopicStatus.NeedReview), new(Guid.NewGuid(), "C", TopicStatus.InProgress)];
        var window = new QuickReviewWindow(store, topics);
        Check(Label(window, "Prompt").StartsWith("No questions"), "Missing bank shows guidance");
        store.CreateBankIfMissing();
        void Bank(params ReviewQuestion[] bank) => File.WriteAllText(store.BankPath, JsonSerializer.Serialize(bank));
        var open = new ReviewQuestion("open", "B", "Open?", "Revealed");
        var choice = new ReviewQuestion("choice", "A", "Pick?", "Yes", ["Yes", "No"], "Because");
        Bank(open, choice, open with { Id = "duplicate" }, open with { Id = "hidden", Topic = "C", Question = "Hidden?" });
        Click(window, "Reload");
        Check(Label(window, "Progress") == "1 of 2" && Label(window, "Topic") == "B",
            "Mixed short session excludes duplicates and ineligible topics and prioritizes Need Review");
        Click(window, "Primary");
        Check(Label(window, "Details") == "Revealed", "Reveal open answer");
        Click(window, "Primary");

        void Submit(int index)
        {
            var choices = Control<StackPanel>(window, "Choices");
            ((RadioButton)choices.Children[index]).IsChecked = true;
            Click(window, "Primary");
        }
        Submit(1);
        Check(Label(window, "Feedback") == "Incorrect" && Label(window, "Details").Contains("Yes") &&
            Label(window, "Details").Contains("Because"), "Incorrect choice shows answer and explanation");
        Click(window, "Primary");
        Check(Label(window, "Details") == "Reviewed  2\nKnown  1\nMarked for review  1\nSkipped  0", "Summary counts");
        Click(window, "ContinueButton");

        window = new QuickReviewWindow(new ReviewStore(directory), topics);
        Check(Label(window, "Prompt") == "Pick?", "Previous miss comes first on reopen");
        Submit(0);
        Check(Label(window, "Feedback") == "Correct", "Correct choice");
        var closed = false;
        window.Closed += (_, _) => closed = true;
        Click(window, "ContinueButton");
        var results = Path.Combine(directory, "review-results.json");
        var before = File.ReadAllText(results);
        Check(closed && JsonSerializer.Deserialize<Dictionary<string, bool>>(before)!["choice"],
            "Closing before advancing preserves submitted answer");
        window = new QuickReviewWindow(store, topics);
        Click(window, "Skip");
        Click(window, "Skip");
        Check(Label(window, "Details").Contains("Skipped  2") && File.ReadAllText(results) == before,
            "Skips count without changing results");
        window.Close();

        Bank(open with { Topic = "A" });
        window = new QuickReviewWindow(store, topics);
        Click(window, "Primary");
        Click(window, "Again");
        window.Close();
        Bank([open with { Topic = "A" }, .. Enumerable.Range(0, 15).Select(i =>
            new ReviewQuestion($"extra{i}", "B", $"Item {i}", "Answer"))]);
        var cards = store.SelectQuestions(topics);
        Check(cards.Count == 10 && cards[0].Item.Id == "open", "Review again persists and session caps at ten");
        Bank(choice with { Answer = "Missing" });
        window = new QuickReviewWindow(store, topics);
        Check(Label(window, "Prompt").Contains("Could not load"), "Invalid multiple choice is rejected safely");
        Click(window, "ContinueButton");
    }
}
