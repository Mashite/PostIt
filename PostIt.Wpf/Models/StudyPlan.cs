using System.Text.Json;
using System.Text.Json.Serialization;

namespace PostIt.Wpf.Models;

public sealed class StudyPlan
{
    public DateOnly? StartDate { get; set; }
    public int TotalDays { get; set; } = 40;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int CurriculumVersion { get; set; }
    public List<StudyTopic> Topics { get; set; } = [];
    public List<Guid>? CurriculumTopicIds { get; set; }
    public List<StudyTopic> ArchivedTopics { get; set; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtraData { get; set; }
}
