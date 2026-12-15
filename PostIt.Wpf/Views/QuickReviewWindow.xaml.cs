using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using PostIt.Wpf.Services;

namespace PostIt.Wpf.Views;

public partial class QuickReviewWindow : Window
{
    private readonly ReviewStore _store;
    private readonly ReviewTopic[] _topics;
    private List<ReviewCard> _cards = [];
    private int _index, _known, _again, _skipped;
    private bool _revealed;
    private string? _selection;

    public QuickReviewWindow(ReviewStore store, ReviewTopic[] topics)
    {
        InitializeComponent();
        _store = store;
        _topics = topics;
        Start();
    }

    private void Start()
    {
        try
        {
            _cards = _store.SelectQuestions(_topics);
            Display();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Display();
            Prompt.Text = "Could not load Quick Review";
            Details.Text = error.Message;
        }
    }

    private void Display()
    {
        Body.ScrollToTop();
        Choices.Children.Clear();
        _selection = null;
        _revealed = false;
        Feedback.Text = Details.Text = "";
        Again.Visibility = Visibility.Collapsed;
        Reload.Visibility = _cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var finished = _index == _cards.Count;
        Primary.Visibility = Skip.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
        if (finished)
        {
            Topic.Text = Progress.Text = "";
            Prompt.Text = _cards.Count == 0 ? "No questions available yet" : "Review complete";
            Details.Text = _cards.Count == 0
                ? "Choose Edit questions to add entries to questions.json, then save and reload. Only questions matching a Completed or Need Review topic appear here."
                : $"Reviewed  {_known + _again}\nKnown  {_known}\nMarked for review  {_again}\nSkipped  {_skipped}";
            ContinueButton.Focus();
            return;
        }

        var card = _cards[_index];
        Topic.Text = card.Topic.Title;
        Progress.Text = $"{_index + 1} of {_cards.Count}";
        Prompt.Text = card.Item.Question;
        Primary.Content = "Show Answer";
        Primary.IsEnabled = true;
        if (card.Item.Options is not { } options) return;

        Primary.Content = "Submit answer";
        Primary.IsEnabled = false;
        foreach (var option in options)
        {
            var choice = new RadioButton
            {
                Content = new TextBlock { Text = option, TextWrapping = TextWrapping.Wrap },
                FontSize = 15, Margin = new Thickness(0, 4, 8, 10)
            };
            choice.Checked += (_, _) => { _selection = option; Primary.IsEnabled = true; };
            Choices.Children.Add(choice);
        }
    }

    private void Primary_Click(object sender, RoutedEventArgs e)
    {
        var item = _cards[_index].Item;
        if (_revealed)
        {
            if (item.Options != null || Record(true)) Advance();
            return;
        }

        if (item.Options == null)
        {
            Primary.Content = "I knew it";
            Again.Visibility = Visibility.Visible;
            Feedback.Text = "Answer";
        }
        else
        {
            var correct = _selection == item.Answer;
            if (!Record(correct)) return;
            Feedback.Text = correct ? "Correct" : "Incorrect";
            Choices.IsEnabled = false;
            Skip.Visibility = Visibility.Collapsed;
            Primary.Content = _index + 1 == _cards.Count ? "See summary" : "Next question";
        }
        _revealed = true;
        Details.Text = (item.Options == null ? "" : "Correct answer: ") + item.Answer +
            (string.IsNullOrWhiteSpace(item.Explanation) ? "" : $"\n\n{item.Explanation}");
        Feedback.BringIntoView();
    }

    private bool Record(bool known)
    {
        try
        {
            _store.Save(_cards[_index].Item.Id, known);
            if (known) _known++; else _again++;
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, error.Message, "Answer not saved", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private void Advance()
    {
        _index++;
        Choices.IsEnabled = true;
        Display();
    }

    private void Again_Click(object sender, RoutedEventArgs e)
    {
        if (Record(false)) Advance();
    }

    private void Skip_Click(object sender, RoutedEventArgs e)
    {
        _skipped++;
        Advance();
    }

    private void Continue_Click(object sender, RoutedEventArgs e) => Close();
    private void Reload_Click(object sender, RoutedEventArgs e) => Start();

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _store.CreateBankIfMissing();
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe"))
                { ArgumentList = { _store.BankPath } });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception)
        {
            MessageBox.Show(this, error.Message, "Could not open questions.json");
        }
    }
}
