using PostIt.Wpf.Models;
using PostIt.Wpf.Services;

namespace PostIt.Wpf.ViewModels;

public sealed class TopicEditorViewModel : ViewModelBase
{
    private string _title;
    private string? _notes;
    private int _dayNumber;
    private int _estimatedMinutes;
    private TopicStatus _status;
    private int _colorIndex;
    private string? _validationMessage;

    public TopicEditorViewModel(string windowTitle, TopicCardViewModel? existing, int defaultDay, int maxDay)
    {
        WindowTitle = windowTitle;
        MaxDay = Math.Max(1, maxDay);
        _title = existing?.Title ?? string.Empty;
        _notes = existing?.Notes;
        _dayNumber = existing?.DayNumber ?? Math.Clamp(defaultDay, 1, MaxDay);
        _estimatedMinutes = existing?.EstimatedMinutes ?? 60;
        _status = existing?.Status ?? TopicStatus.NotStarted;
        _colorIndex = NoteColors.NormalizeIndex(existing?.ColorIndex ?? 0);
        StatusOptions = Enum.GetValues<TopicStatus>();
    }

    public string WindowTitle { get; }
    public int MaxDay { get; }
    public TopicStatus[] StatusOptions { get; }
    public IReadOnlyList<string> ColorOptions => NoteColors.Names;

    public int ColorIndex
    {
        get => _colorIndex;
        set => SetProperty(ref _colorIndex, value);
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string? Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    public int DayNumber
    {
        get => _dayNumber;
        set => SetProperty(ref _dayNumber, Math.Clamp(value, 1, MaxDay));
    }

    public int EstimatedMinutes
    {
        get => _estimatedMinutes;
        set => SetProperty(ref _estimatedMinutes, Math.Max(5, value));
    }

    public TopicStatus Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string? ValidationMessage
    {
        get => _validationMessage;
        private set => SetProperty(ref _validationMessage, value);
    }

    public bool TryValidate()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            ValidationMessage = "Give the note a topic name.";
            return false;
        }

        ValidationMessage = null;
        return true;
    }
}
