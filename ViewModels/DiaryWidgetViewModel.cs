using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The optional diary widget of the start page (issue #25): a rule-based one-sentence summary of one day,
/// today by default, browsed day by day inside the widget. A tap opens the diary page on the shown day; the
/// secondary actions jump back to today, open the diary or log something. Hidden while the diary feature is off.
/// </summary>
public partial class DiaryWidgetViewModel : ViewModelBase
{
    private readonly IDataPoolService _dataPool;
    private readonly IDiarySummaryBuilder _summaryBuilder;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly DiaryDayCursor _cursor;
    private int _loadVersion;

    [ObservableProperty]
    private bool isAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsToday), nameof(DayHeadline), nameof(DateText), nameof(AccessibleText))]
    [NotifyCanExecuteChangedFor(nameof(NextDayCommand))]
    private DateOnly selectedDay;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleText))]
    private string summaryText = string.Empty;

    [ObservableProperty]
    private bool isIncomplete;

    [ObservableProperty]
    private bool isLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryWidgetViewModel"/> class.
    /// </summary>
    public DiaryWidgetViewModel(
        IDataPoolService dataPool,
        IDiarySummaryBuilder summaryBuilder,
        IFeatureFlagService features,
        INavigationService navigation,
        IDialogService dialogs,
        TimeProvider timeProvider,
        ILogger<DiaryWidgetViewModel> logger)
        : base(logger)
    {
        _dataPool = dataPool;
        _summaryBuilder = summaryBuilder;
        _features = features;
        _navigation = navigation;
        _dialogs = dialogs;
        _cursor = new DiaryDayCursor(timeProvider);
        selectedDay = _cursor.Day;
        RefreshAvailability();
    }

    /// <summary>Gets a value indicating whether today is shown; there is no browsing into the future.</summary>
    public bool IsToday => SelectedDay >= _cursor.Today;

    /// <summary>Gets the day headline, e.g. "Heute" or "Vor 3 Tagen".</summary>
    public string DayHeadline => DiaryPresentation.GetDayHeadline(SelectedDay, _cursor.Today);

    /// <summary>Gets the full date of the shown day.</summary>
    public string DateText => DiaryPresentation.GetDateText(SelectedDay);

    /// <summary>Gets the text read by screen readers for the whole widget.</summary>
    public string AccessibleText => string.Format(AppResources.DiaryWidgetAccessibleFormat, DayHeadline, SummaryText);

    /// <summary>Shows or hides the widget with the diary feature; call after the feature flags changed.</summary>
    public void RefreshAvailability() => IsAvailable = _features.IsEnabled(FeatureNames.Diary);

    /// <summary>Loads the shown day; a widget left on today follows the date. Does nothing while the diary is off.</summary>
    [RelayCommand]
    private Task LoadAsync()
    {
        RefreshAvailability();
        if (!IsAvailable)
        {
            return Task.CompletedTask;
        }

        SelectedDay = _cursor.Refresh();
        return LoadDayAsync();
    }

    /// <summary>Shows the day before.</summary>
    [RelayCommand]
    private Task PreviousDayAsync()
    {
        SelectedDay = _cursor.Previous();
        return LoadDayAsync();
    }

    /// <summary>Shows the day after; never beyond today.</summary>
    [RelayCommand(CanExecute = nameof(CanGoToNextDay))]
    private Task NextDayAsync()
    {
        SelectedDay = _cursor.Next();
        return LoadDayAsync();
    }

    /// <summary>Jumps back to today.</summary>
    [RelayCommand]
    private Task GoToTodayAsync()
    {
        SelectedDay = _cursor.Select(_cursor.Today);
        return LoadDayAsync();
    }

    /// <summary>Main action: opens the full diary page on the shown day.</summary>
    [RelayCommand]
    private Task OpenDiaryAsync() => RunSafeAsync(() => _navigation.GoToAsync(DiaryViewModel.CreateLocation(SelectedDay)));

    /// <summary>Secondary actions of the long press and the three-dot button.</summary>
    [RelayCommand]
    private Task ShowActionsAsync() => RunSafeAsync(async () =>
    {
        var actions = new List<(string Title, Func<Task> Run)>();
        if (!IsToday)
        {
            actions.Add((AppResources.DiaryWidgetActionToday, GoToTodayAsync));
        }

        actions.Add((AppResources.DiaryWidgetActionOpen, () => _navigation.GoToAsync(DiaryViewModel.CreateLocation(SelectedDay))));
        if (_features.IsEnabled(FeatureNames.DailyLog))
        {
            actions.Add((AppResources.DiaryWidgetActionLog, () => _navigation.GoToAsync(Routes.LogEvent)));
        }

        var choice = await _dialogs.ChooseAsync(AppResources.DiaryWidgetActionsTitle, AppResources.CommonCancel, actions.Select(a => a.Title).ToList());
        var chosen = actions.FirstOrDefault(a => a.Title == choice);
        if (chosen.Run is not null)
        {
            await chosen.Run();
        }
    });

    private bool CanGoToNextDay() => !IsToday;

    private Task LoadDayAsync() => RunSafeAsync(async () =>
    {
        // Fast swipes start several loads: only the latest one may update the widget.
        var version = ++_loadVersion;
        var day = SelectedDay;

        var result = await _dataPool.GetDayAsync(day);
        if (version != _loadVersion)
        {
            return;
        }

        SummaryText = _summaryBuilder.Build(day, _cursor.Today, result.Entries).Text;
        IsIncomplete = !result.IsComplete;
        IsLoaded = true;
    });
}
