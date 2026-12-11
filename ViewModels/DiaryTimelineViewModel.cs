using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The flat diary timeline of the start page: one read-only day at a time from the data pool, browsed with
/// arrows or swipes and brought back to today with one tap. On today it also previews the latest entries of
/// yesterday.
/// </summary>
public partial class DiaryTimelineViewModel : ViewModelBase
{
    /// <summary>Number of yesterday's latest entries previewed on today.</summary>
    public const int YesterdayPreviewCount = 4;

    private readonly IDataPoolService _dataPool;
    private readonly TimeProvider _timeProvider;
    private int _loadVersion;
    private bool _followsToday = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsToday), nameof(DayHeadline), nameof(DateText), nameof(EmptyText))]
    [NotifyCanExecuteChangedFor(nameof(NextDayCommand))]
    private DateOnly selectedDay;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private IReadOnlyList<DiaryEntryViewModel> entries = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasYesterdayPreview))]
    private IReadOnlyList<DiaryEntryViewModel> yesterdayPreview = [];

    [ObservableProperty]
    private bool isIncomplete;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool isLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryTimelineViewModel"/> class.
    /// </summary>
    public DiaryTimelineViewModel(IDataPoolService dataPool, TimeProvider timeProvider, ILogger<DiaryTimelineViewModel> logger)
        : base(logger)
    {
        _dataPool = dataPool;
        _timeProvider = timeProvider;
        selectedDay = Today;
    }

    /// <summary>Gets the current local day.</summary>
    public DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>Gets a value indicating whether today is shown; there is no browsing into the future.</summary>
    public bool IsToday => SelectedDay >= Today;

    /// <summary>Gets the large day headline, e.g. "Heute" or "Vor 3 Tagen".</summary>
    public string DayHeadline => DiaryPresentation.GetDayHeadline(SelectedDay, Today);

    /// <summary>Gets the full date of the shown day.</summary>
    public string DateText => DiaryPresentation.GetDateText(SelectedDay);

    /// <summary>Gets the calm message of a day without entries.</summary>
    public string EmptyText => IsToday ? AppResources.DiaryEmptyToday : AppResources.DiaryEmptyDay;

    /// <summary>Gets a value indicating whether the loaded day has no entries.</summary>
    public bool IsEmpty => IsLoaded && Entries.Count == 0;

    /// <summary>Gets a value indicating whether yesterday's latest entries are previewed.</summary>
    public bool HasYesterdayPreview => YesterdayPreview.Count > 0;

    /// <summary>
    /// Loads the shown day. A timeline left on today follows the date, so it shows the new day after midnight.
    /// </summary>
    [RelayCommand]
    private Task LoadAsync()
    {
        if (_followsToday)
        {
            SelectedDay = Today;
        }

        return LoadDayAsync();
    }

    /// <summary>Shows the day before.</summary>
    [RelayCommand]
    private Task PreviousDayAsync() => ShowDayAsync(SelectedDay.AddDays(-1));

    /// <summary>Shows the day after; never beyond today.</summary>
    [RelayCommand(CanExecute = nameof(CanGoToNextDay))]
    private Task NextDayAsync() => ShowDayAsync(SelectedDay.AddDays(1));

    /// <summary>Jumps back to today from any day.</summary>
    [RelayCommand]
    private Task GoToTodayAsync() => ShowDayAsync(Today);

    /// <summary>Opens yesterday from its preview on today.</summary>
    [RelayCommand]
    private Task ShowYesterdayAsync() => ShowDayAsync(Today.AddDays(-1));

    private bool CanGoToNextDay() => !IsToday;

    private Task ShowDayAsync(DateOnly day)
    {
        var today = Today;
        SelectedDay = day > today ? today : day;
        _followsToday = SelectedDay == today;
        return LoadDayAsync();
    }

    private Task LoadDayAsync() => RunSafeAsync(async () =>
    {
        // Fast taps start several loads: only the latest one may update the timeline.
        var version = ++_loadVersion;
        var day = SelectedDay;
        var isToday = IsToday;
        var yesterday = day.AddDays(-1);

        var result = await _dataPool.GetEntriesAsync(new DataPoolRange(isToday ? yesterday : day, day));
        if (version != _loadVersion)
        {
            return;
        }

        Entries = result.ForDay(day).Select(DiaryPresentation.CreateEntry).ToList();
        YesterdayPreview = isToday
            ? result.ForDay(yesterday).TakeLast(YesterdayPreviewCount).Select(DiaryPresentation.CreateEntry).ToList()
            : [];
        IsIncomplete = !result.IsComplete;
        IsLoaded = true;
    });
}
