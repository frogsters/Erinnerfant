using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The flat diary timeline of the diary page: one read-only day at a time from the data pool, browsed with
/// arrows or swipes and brought back to today with one tap. On today it also previews the latest entries of
/// yesterday.
/// </summary>
public partial class DiaryTimelineViewModel : ViewModelBase
{
    /// <summary>Number of yesterday's latest entries previewed on today.</summary>
    public const int YesterdayPreviewCount = 4;

    private readonly IDataPoolService _dataPool;
    private readonly DiaryDayCursor _cursor;
    private int _loadVersion;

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
        _cursor = new DiaryDayCursor(timeProvider);
        selectedDay = _cursor.Day;
    }

    /// <summary>Gets the current local day.</summary>
    public DateOnly Today => _cursor.Today;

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
        SelectedDay = _cursor.Refresh();
        return LoadDayAsync();
    }

    /// <summary>
    /// Selects the day to show without loading it, e.g. the day passed by the start page before the diary page
    /// appears and loads; never beyond today.
    /// </summary>
    /// <param name="day">The local day to show.</param>
    public void SelectDay(DateOnly day) => SelectedDay = _cursor.Select(day);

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
        SelectDay(day);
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
