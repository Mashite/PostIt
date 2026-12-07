using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using PostIt.Wpf.Models;
using PostIt.Wpf.Services;
using PostIt.Wpf.Views;

namespace PostIt.Wpf.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private enum BoardView { Today, SelectedDay, AllDays }

    private readonly IStudyPlanStore _store;
    private DateOnly _startDate;
    private DateOnly _today;
    private BoardView _view;
    private int _totalDays;
    private string _searchText = string.Empty;
    private bool _hideCompletedDays;
    private int _completedCount;
    private int _inProgressCount;
    private int _needReviewCount;
    private int _totalCount;
    private int _remainingMinutes;
    private double _progressPercent;
    private DayBoardViewModel? _selectedDay;

    public MainViewModel(IStudyPlanStore store)
    {
        _store = store;
        Days = [];
        VisibleDays = [];

        SelectDayCommand = new RelayCommand<DayBoardViewModel>(SelectDay);
        ShowTodayCommand = new RelayCommand(ShowToday);
        ShowAllDaysCommand = new RelayCommand(ShowAllDays);
        AddTopicCommand = new RelayCommand(AddTopic);
        EditTopicCommand = new RelayCommand<TopicCardViewModel>(EditTopic);
        DeleteTopicCommand = new RelayCommand<TopicCardViewModel>(DeleteTopic);
        RestoreDefaultPlanCommand = new RelayCommand(RestoreDefaultPlan);
        ApplyDaysCommand = new RelayCommand(ApplyDays);

        Load();
    }

    public ObservableCollection<DayBoardViewModel> Days { get; }
    public ObservableCollection<DayBoardViewModel> VisibleDays { get; }

    public ICommand SelectDayCommand { get; }
    public ICommand ShowTodayCommand { get; }
    public ICommand ShowAllDaysCommand { get; }
    public ICommand AddTopicCommand { get; }
    public ICommand EditTopicCommand { get; }
    public ICommand DeleteTopicCommand { get; }
    public ICommand RestoreDefaultPlanCommand { get; }
    public ICommand ApplyDaysCommand { get; }

    public int TotalDays
    {
        get => _totalDays;
        set => SetProperty(ref _totalDays, Math.Clamp(value, 1, 180));
    }

    public DateTime LatestStartDate => DateTime.MaxValue.Date.AddDays(-179);

    public DateTime? StartDate
    {
        get => _startDate.ToDateTime(TimeOnly.MinValue);
        set
        {
            if (value is not DateTime date || date.Date > LatestStartDate ||
                !SetProperty(ref _startDate, DateOnly.FromDateTime(date)))
            {
                return;
            }

            foreach (var day in Days)
            {
                day.SetDate(_startDate.AddDays(day.DayNumber - 1));
            }

            if (IsToday)
            {
                ShowToday();
            }

            PersistAndRefresh();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplyFilter();
            }
        }
    }

    public bool HideCompletedDays
    {
        get => _hideCompletedDays;
        set
        {
            if (SetProperty(ref _hideCompletedDays, value))
            {
                ApplyFilter();
            }
        }
    }

    public DayBoardViewModel? DayPickerSelection
    {
        get => IsAllDays ? null : _selectedDay;
        set
        {
            if (value is not null && !ReferenceEquals(value, DayPickerSelection))
            {
                ChangeView(BoardView.SelectedDay, value);
            }
        }
    }

    public bool IsAllDays => _view == BoardView.AllDays;
    public bool IsToday => _view == BoardView.Today;
    public bool HasVisibleDays => VisibleDays.Count > 0;
    public string EmptyBoardMessage => IsAllDays
        ? "No study days match your filters."
        : $"No study day is scheduled for today, {_today:MMM d}. Choose another study day to see its cards.";

    public string AddTopicLabel => _selectedDay is null
        ? "+ Add topic"
        : $"+ Add to day {_selectedDay.DayNumber}";

    public int CompletedCount
    {
        get => _completedCount;
        private set
        {
            if (SetProperty(ref _completedCount, value))
            {
                OnPropertyChanged(nameof(CompletedSummary));
            }
        }
    }

    public int InProgressCount
    {
        get => _inProgressCount;
        private set => SetProperty(ref _inProgressCount, value);
    }

    public int NeedReviewCount
    {
        get => _needReviewCount;
        private set => SetProperty(ref _needReviewCount, value);
    }

    public int TotalCount
    {
        get => _totalCount;
        private set
        {
            if (SetProperty(ref _totalCount, value))
            {
                OnPropertyChanged(nameof(CompletedSummary));
            }
        }
    }

    public string CompletedSummary => $"{CompletedCount} / {TotalCount}";

    public int RemainingMinutes
    {
        get => _remainingMinutes;
        private set
        {
            if (SetProperty(ref _remainingMinutes, value))
            {
                OnPropertyChanged(nameof(RemainingLabel));
            }
        }
    }

    public double ProgressPercent
    {
        get => _progressPercent;
        private set
        {
            if (SetProperty(ref _progressPercent, value))
            {
                OnPropertyChanged(nameof(ProgressLabel));
            }
        }
    }

    public string ProgressLabel => TotalCount == 0
        ? "Add a note to start"
        : $"{ProgressPercent:0}% complete";

    public string RemainingLabel
    {
        get
        {
            if (RemainingMinutes <= 0)
            {
                return "No remaining study time";
            }

            var hours = RemainingMinutes / 60;
            var minutes = RemainingMinutes % 60;
            return hours == 0
                ? $"{minutes} min left"
                : minutes == 0
                    ? $"{hours}h left"
                    : $"{hours}h {minutes}m left";
        }
    }

    private void Load()
    {
        var plan = _store.Load();
        if (plan.StartDate is null)
        {
            plan.StartDate = DateOnly.FromDateTime(DateTime.Today);
            _store.Save(plan);
        }

        RebuildFromPlan(plan);
    }

    private void RebuildFromPlan(StudyPlan plan)
    {
        TotalDays = plan.TotalDays;
        _startDate = plan.StartDate ?? DateOnly.FromDateTime(DateTime.Today);
        _startDate = _startDate > DateOnly.FromDateTime(LatestStartDate)
            ? DateOnly.FromDateTime(LatestStartDate)
            : _startDate;
        OnPropertyChanged(nameof(StartDate));
        Days.Clear();

        for (var day = 1; day <= TotalDays; day++)
        {
            Days.Add(CreateDay(day));
        }

        foreach (var topic in plan.Topics.OrderBy(t => t.DayNumber).ThenBy(t => t.Title))
        {
            var dayNumber = Math.Clamp(topic.DayNumber, 1, TotalDays);
            topic.DayNumber = dayNumber;
            var card = CreateCard(topic);
            Days[dayNumber - 1].Topics.Add(card);
        }

        RefreshAllStats();
        ShowToday();
    }

    private DayBoardViewModel CreateDay(int dayNumber) =>
        new(dayNumber, _startDate.AddDays(dayNumber - 1));

    public void RefreshToday()
    {
        if (IsToday && _today != DateOnly.FromDateTime(DateTime.Today))
        {
            ShowToday();
        }
    }

    private void ShowToday()
    {
        _today = DateOnly.FromDateTime(DateTime.Today);
        ChangeView(BoardView.Today, Days.FirstOrDefault(day => day.Date == _today));
    }

    private void ShowAllDays() => ChangeView(BoardView.AllDays, _selectedDay ?? Days.FirstOrDefault());

    private void SelectDay(DayBoardViewModel? day) => ChangeView(_view, day);

    private void ChangeView(BoardView view, DayBoardViewModel? day)
    {
        if (_selectedDay is not null)
        {
            _selectedDay.IsSelected = false;
        }

        _view = view;
        _selectedDay = day;
        if (day is not null)
        {
            day.IsSelected = true;
        }

        OnPropertyChanged(nameof(IsToday));
        OnPropertyChanged(nameof(IsAllDays));
        OnPropertyChanged(nameof(DayPickerSelection));
        OnPropertyChanged(nameof(AddTopicLabel));
        ApplyFilter();
    }

    public void MoveTopic(TopicCardViewModel card, int targetDay)
    {
        if (targetDay < 1 || targetDay > Days.Count || card.DayNumber == targetDay)
        {
            return;
        }

        Days[card.DayNumber - 1].Topics.Remove(card);
        card.MoveToDay(targetDay);
        Days[targetDay - 1].Topics.Add(card);
        SelectDay(Days[targetDay - 1]);
        PersistAndRefresh();
    }

    private TopicCardViewModel CreateCard(StudyTopic topic)
    {
        return new TopicCardViewModel(topic, PersistAndRefresh, EditTopicCommand, DeleteTopicCommand);
    }

    private void AddTopic()
    {
        var defaultDay = _selectedDay?.DayNumber ?? 1;
        var editor = new TopicEditorViewModel("New sticky note", null, defaultDay, Days.Count);
        var window = new TopicEditorWindow(editor)
        {
            Owner = Application.Current.MainWindow
        };

        if (window.ShowDialog() != true)
        {
            return;
        }

        var topic = new StudyTopic
        {
            Title = editor.Title.Trim(),
            Notes = editor.Notes,
            DayNumber = editor.DayNumber,
            EstimatedMinutes = editor.EstimatedMinutes,
            Status = editor.Status,
            ColorIndex = editor.ColorIndex
        };

        Days[topic.DayNumber - 1].Topics.Add(CreateCard(topic));
        if (!IsAllDays && _selectedDay?.DayNumber != topic.DayNumber)
        {
            ChangeView(BoardView.SelectedDay, Days[topic.DayNumber - 1]);
        }

        PersistAndRefresh();
    }

    private void EditTopic(TopicCardViewModel? card)
    {
        if (card is null)
        {
            return;
        }

        var editor = new TopicEditorViewModel("Topic details", card, card.DayNumber, Days.Count);
        var window = new TopicEditorWindow(editor)
        {
            Owner = Application.Current.MainWindow
        };

        if (window.ShowDialog() != true)
        {
            return;
        }

        var oldDay = card.DayNumber;
        card.ApplyDetails(editor);

        if (oldDay != editor.DayNumber)
        {
            Days[oldDay - 1].Topics.Remove(card);
            card.MoveToDay(editor.DayNumber);
            Days[editor.DayNumber - 1].Topics.Add(card);
        }

        PersistAndRefresh();
    }

    private void DeleteTopic(TopicCardViewModel? card)
    {
        if (card is null)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"Remove “{card.Title}” from the wall?",
            "Remove note",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        Days[card.DayNumber - 1].Topics.Remove(card);
        PersistAndRefresh();
    }

    private void ApplyDays()
    {
        if (TotalDays > Days.Count)
        {
            for (var day = Days.Count + 1; day <= TotalDays; day++)
            {
                Days.Add(CreateDay(day));
            }
        }
        else if (TotalDays < Days.Count)
        {
            var overflow = Days.Skip(TotalDays).SelectMany(d => d.Topics).ToList();
            while (Days.Count > TotalDays)
            {
                Days.RemoveAt(Days.Count - 1);
            }

            foreach (var card in overflow)
            {
                card.MoveToDay(TotalDays);
                Days[TotalDays - 1].Topics.Add(card);
            }
        }

        if (IsToday)
        {
            ShowToday();
        }
        else if (_selectedDay is null || _selectedDay.DayNumber > TotalDays)
        {
            SelectDay(Days[^1]);
        }

        PersistAndRefresh();
    }

    private void RestoreDefaultPlan()
    {
        var confirm = MessageBox.Show(
            "Replace the current wall with the default 40-day senior .NET interview plan? Your progress will be reset.",
            "Restore default plan",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        var plan = DefaultStudyPlan.Create(40);
        _store.Save(plan);
        RebuildFromPlan(plan);
    }

    private void PersistAndRefresh()
    {
        var plan = new StudyPlan
        {
            StartDate = _startDate,
            TotalDays = Days.Count,
            Topics = Days.SelectMany(d => d.Topics).Select(t => t.ToModel()).ToList()
        };
        _store.Save(plan);
        RefreshAllStats();
        ApplyFilter();
    }

    private void RefreshAllStats()
    {
        foreach (var day in Days)
        {
            day.RefreshStats();
        }

        var all = Days.SelectMany(d => d.Topics).ToList();
        TotalCount = all.Count;
        CompletedCount = all.Count(t => t.Status == TopicStatus.Completed);
        InProgressCount = all.Count(t => t.Status == TopicStatus.InProgress);
        NeedReviewCount = all.Count(t => t.Status == TopicStatus.NeedReview);
        RemainingMinutes = all.Where(t => t.Status != TopicStatus.Completed).Sum(t => t.EstimatedMinutes);
        ProgressPercent = TotalCount == 0 ? 0 : CompletedCount * 100.0 / TotalCount;
        OnPropertyChanged(nameof(ProgressLabel));
    }

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        List<DayBoardViewModel> visible = [];

        if (IsAllDays)
        {
            foreach (var day in Days)
            {
                var matchesSearch = string.IsNullOrEmpty(query) ||
                    day.Topics.Any(t => t.Title.Contains(query, StringComparison.OrdinalIgnoreCase));
                var hide = HideCompletedDays && day.TopicCount > 0 && day.CompletedCount == day.TopicCount;
                if (matchesSearch && !hide)
                {
                    visible.Add(day);
                }
            }
        }
        else if (_selectedDay is not null)
        {
            visible.Add(_selectedDay);
        }

        if (!VisibleDays.SequenceEqual(visible))
        {
            VisibleDays.Clear();
            foreach (var day in visible)
            {
                VisibleDays.Add(day);
            }
        }

        OnPropertyChanged(nameof(HasVisibleDays));
        OnPropertyChanged(nameof(EmptyBoardMessage));
    }
}
