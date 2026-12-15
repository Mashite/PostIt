using System.Collections.ObjectModel;

namespace PostIt.Wpf.ViewModels;

public sealed class DayBoardViewModel : ViewModelBase
{
    private int _remainingMinutes;
    private int _estimatedMinutes;
    private int _completedCount;
    private int _needReviewCount;
    private int _topicCount;
    private bool _isSelected;
    private bool _isDropTarget;

    public DayBoardViewModel(int dayNumber, DateOnly date)
    {
        DayNumber = dayNumber;
        Date = date;
        Topics = [];
    }

    public int DayNumber { get; }

    public DateOnly Date { get; private set; }

    public string Header => $"Day {DayNumber} · {Date:ddd, MMM d}";

    public void SetDate(DateOnly date)
    {
        Date = date;
        OnPropertyChanged(nameof(Header));
    }

    public ObservableCollection<TopicCardViewModel> Topics { get; }

    public int TopicCount
    {
        get => _topicCount;
        private set
        {
            if (SetProperty(ref _topicCount, value))
            {
                OnPropertyChanged(nameof(Summary));
            }
        }
    }

    public int CompletedCount
    {
        get => _completedCount;
        private set
        {
            if (SetProperty(ref _completedCount, value))
            {
                OnPropertyChanged(nameof(Summary));
            }
        }
    }

    public int RemainingMinutes
    {
        get => _remainingMinutes;
        private set => SetProperty(ref _remainingMinutes, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public bool IsDropTarget
    {
        get => _isDropTarget;
        set => SetProperty(ref _isDropTarget, value);
    }

    public string Summary => TopicCount == 0
        ? "No topics yet"
        : $"{CompletedCount}/{TopicCount} completed · {_needReviewCount} need review · {_estimatedMinutes} min planned";

    public void RefreshStats()
    {
        TopicCount = Topics.Count;
        CompletedCount = Topics.Count(t => t.Status == Models.TopicStatus.Completed);
        SetProperty(ref _needReviewCount, Topics.Count(t => t.Status == Models.TopicStatus.NeedReview), nameof(Summary));
        SetProperty(ref _estimatedMinutes, Topics.Sum(t => t.EstimatedMinutes), nameof(Summary));
        RemainingMinutes = Topics
            .Where(t => t.Status != Models.TopicStatus.Completed)
            .Sum(t => t.EstimatedMinutes);
    }
}
