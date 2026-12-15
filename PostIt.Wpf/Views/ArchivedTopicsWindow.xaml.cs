using System.Text.Json;
using System.Windows;
using PostIt.Wpf.Models;

namespace PostIt.Wpf.Views;

public partial class ArchivedTopicsWindow : Window
{
    public ArchivedTopicsWindow(IEnumerable<StudyTopic> topics)
    {
        InitializeComponent();
        DataContext = topics.OrderBy(topic => topic.DayNumber).ThenBy(topic => topic.Title).Select(topic => new
        {
            topic.Title,
            topic.Notes,
            Summary = $"Day {topic.DayNumber} · {topic.EstimatedMinutes} min planned · {topic.Status}",
            History = topic.ExtraData is { Count: > 0 }
                ? JsonSerializer.Serialize(topic.ExtraData, new JsonSerializerOptions { WriteIndented = true }) : null
        }).ToList();
    }
}
