using System.Text.Json;
using System.Text.Json.Serialization;

namespace PostIt.Wpf.Models;

public sealed class StudyTopic
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int DayNumber { get; set; } = 1;
    public int EstimatedMinutes { get; set; } = 60;
    public TopicStatus Status { get; set; } = TopicStatus.NotStarted;
    public int ColorIndex { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtraData { get; set; }
}
