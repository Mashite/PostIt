namespace PostIt.Wpf.Models;

public sealed class StudyPlan
{
    public DateOnly? StartDate { get; set; }
    public int TotalDays { get; set; } = 40;
    public List<StudyTopic> Topics { get; set; } = [];
}
