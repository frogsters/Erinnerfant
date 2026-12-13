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
/// The Today panel of the start page (issues #53, #60): a full-width strip beneath the header with a rough
/// summary of today only and two short buttons, "Notiz" for a quick note and "Tagebuch" for the diary. Other days
/// are browsed in the diary itself. Each button follows its own feature: the note the feature
/// <see cref="FeatureNames.DailyLog"/>, the diary the feature <see cref="FeatureNames.Diary"/>.
/// </summary>
public partial class DashboardTodayCardViewModel : ViewModelBase
{
    private readonly IDataPoolService _dataPool;
    private readonly IDiarySummaryBuilder _summaryBuilder;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _timeProvider;
    private int _loadVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAvailable))]
    private bool isNoteAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAvailable))]
    private bool isDiaryAvailable;

    [ObservableProperty]
    private string summaryText = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardTodayCardViewModel"/> class.
    /// </summary>
    public DashboardTodayCardViewModel(
        IDataPoolService dataPool,
        IDiarySummaryBuilder summaryBuilder,
        IFeatureFlagService features,
        INavigationService navigation,
        TimeProvider timeProvider,
        ILogger<DashboardTodayCardViewModel> logger)
        : base(logger)
    {
        _dataPool = dataPool;
        _summaryBuilder = summaryBuilder;
        _features = features;
        _navigation = navigation;
        _timeProvider = timeProvider;
        RefreshAvailability();
    }

    /// <summary>Gets a value indicating whether the panel is shown: at least one of its two buttons has its feature on.</summary>
    public bool IsAvailable => IsNoteAvailable || IsDiaryAvailable;

    /// <summary>Shows or hides the panel and its buttons with the feature flags; call after they changed.</summary>
    public void RefreshAvailability()
    {
        IsNoteAvailable = _features.IsEnabled(FeatureNames.DailyLog);
        IsDiaryAvailable = _features.IsEnabled(FeatureNames.Diary);
    }

    /// <summary>Reads today's entries again and summarizes them; does nothing while both features are off.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        RefreshAvailability();
        if (!IsAvailable)
        {
            return;
        }

        var version = ++_loadVersion;
        var today = GetToday();
        var summary = string.Empty;
        try
        {
            var result = await _dataPool.GetDayAsync(today);

            // A source that failed may hold entries, so an empty day is never claimed from an incomplete read.
            summary = result.IsComplete || result.Entries.Count > 0
                ? _summaryBuilder.Build(today, today, result.Entries).Text
                : AppResources.DiaryIncompleteHint;
        }
        catch (Exception ex)
        {
            // The panel is a friendly extra: without a summary its buttons keep working.
            Logger.LogError(ex, "Reading today for the Today panel failed");
        }

        if (version == _loadVersion)
        {
            SummaryText = summary;
        }
    }

    /// <summary>Opens "Was war heute wichtig?" to note something about today.</summary>
    [RelayCommand]
    private Task OpenNoteAsync() => RunSafeAsync(() => _navigation.GoToAsync(Routes.LogEvent));

    /// <summary>Opens the diary on today.</summary>
    [RelayCommand]
    private Task OpenDiaryAsync() => RunSafeAsync(() => _navigation.GoToAsync(DiaryViewModel.CreateLocation(GetToday())));

    private DateOnly GetToday() => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
}
