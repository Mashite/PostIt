using System.Text.Json;
using System.Windows.Input;
using PostIt.Wpf.Models;

namespace PostIt.Wpf.ViewModels;

public sealed class TopicCardViewModel : ViewModelBase
{
    private readonly Action _onChanged;
    private readonly Dictionary<string, JsonElement>? _extraData;
    private string _title;
    private string? _notes;
    private int _dayNumber;
    private int _estimatedMinutes;
    private TopicStatus _status;
    private int _colorIndex;

    public TopicCardViewModel(StudyTopic topic, Action onChanged, ICommand editCommand, ICommand deleteCommand,
        string? studyHint = null)
    {
        Id = topic.Id;
        StudyHint = studyHint;
        _extraData = topic.ExtraData;
        _title = topic.Title;
        _notes = topic.Notes;
        _dayNumber = topic.DayNumber;
        _estimatedMinutes = topic.EstimatedMinutes;
        _status = topic.Status;
        _colorIndex = topic.ColorIndex;
        _onChanged = onChanged;
        EditCommand = editCommand;
        DeleteCommand = deleteCommand;
        CycleStatusCommand = new RelayCommand(CycleStatus);
    }

    public Guid Id { get; }
    public string? StudyHint { get; }
    public decimal ActualMinutes => _extraData?.TryGetValue("actualMinutes", out var value) == true &&
        value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var minutes) && minutes >= 0 ? minutes : 0;

    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand CycleStatusCommand { get; }

    public string Title => _title;
    public string? Notes => _notes;
    public int DayNumber => _dayNumber;
    public int EstimatedMinutes => _estimatedMinutes;
    public TopicStatus Status => _status;
    public int ColorIndex => _colorIndex;
    public string? SavedStudyPrompt => _extraData?.TryGetValue("studyPrompt", out var prompt) == true &&
        prompt.ValueKind == JsonValueKind.String ? prompt.GetString() : null;

    public void MoveToDay(int dayNumber)
    {
        SetProperty(ref _dayNumber, dayNumber, nameof(DayNumber));
    }

    public void ApplyDetails(TopicEditorViewModel editor)
    {
        SetProperty(ref _title, editor.Title.Trim(), nameof(Title));
        SetProperty(ref _notes, editor.Notes, nameof(Notes));
        SetProperty(ref _estimatedMinutes, editor.EstimatedMinutes, nameof(EstimatedMinutes));
        SetProperty(ref _status, editor.Status, nameof(Status));
        SetProperty(ref _colorIndex, editor.ColorIndex, nameof(ColorIndex));
    }

    public double Tilt => ((Id.GetHashCode() % 7) - 3) * 0.8;

    public StudyTopic ToModel() => new()
    {
        Id = Id,
        Title = Title,
        Notes = Notes,
        DayNumber = DayNumber,
        EstimatedMinutes = EstimatedMinutes,
        Status = Status,
        ColorIndex = ColorIndex,
        ExtraData = _extraData
    };

    private void CycleStatus()
    {
        var nextStatus = Status switch
        {
            TopicStatus.NotStarted => TopicStatus.InProgress,
            TopicStatus.InProgress => TopicStatus.Completed,
            TopicStatus.Completed => TopicStatus.NeedReview,
            _ => TopicStatus.NotStarted
        };
        SetProperty(ref _status, nextStatus, nameof(Status));
        _onChanged();
    }
}
