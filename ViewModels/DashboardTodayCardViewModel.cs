using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The invitation part of the Today card of the start page (issue #53), which sits directly beneath the help button
/// together with the day summary of the diary widget: a warm, daily changing question and the button to note what was
/// important today. It knows three states: nothing recorded today, only appointments or calls but no personal note,
/// and a personal note already written. Hidden while the feature <see cref="FeatureNames.DailyLog"/> is off.
/// </summary>
public partial class DashboardTodayCardViewModel : ViewModelBase
{
    private readonly IDataPoolService _dataPool;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly ITodayPromptProvider _prompts;
    private readonly TimeProvider _timeProvider;
    private int _loadVersion;

    [ObservableProperty]
    private bool isAvailable;

    [ObservableProperty]
    private bool isStandalone;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInviting), nameof(HasNote), nameof(ActionText), nameof(ActionDescription))]
    private TodayCardState state = TodayCardState.NoNote;

    [ObservableProperty]
    private string promptText = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardTodayCardViewModel"/> class.
    /// </summary>
    public DashboardTodayCardViewModel(
        IDataPoolService dataPool,
        IFeatureFlagService features,
        INavigationService navigation,
        ITodayPromptProvider prompts,
        TimeProvider timeProvider,
        ILogger<DashboardTodayCardViewModel> logger)
        : base(logger)
    {
        _dataPool = dataPool;
        _features = features;
        _navigation = navigation;
        _prompts = prompts;
        _timeProvider = timeProvider;
        RefreshAvailability();
        UpdatePrompt();
    }

    /// <summary>Gets a value indicating whether the card invites to a note, i.e. no personal note exists yet today.</summary>
    public bool IsInviting => State != TodayCardState.HasNote;

    /// <summary>Gets a value indicating whether a personal note exists today, so the button only offers to add more.</summary>
    public bool HasNote => State == TodayCardState.HasNote;

    /// <summary>Gets the text of the button: the question of the daily log, or the offer to add more.</summary>
    public string ActionText => HasNote ? AppResources.TodayCardAddMoreButton : AppResources.MainLogEventButton;

    /// <summary>Gets the text read by screen readers for the button.</summary>
    public string ActionDescription => HasNote ? AppResources.TodayCardAddMoreDescription : AppResources.TodayCardNoteDescription;

    /// <summary>
    /// Shows or hides the card with the feature flags; call after they changed. Without the diary feature the card has
    /// no day summary to join and appears as a card of its own.
    /// </summary>
    public void RefreshAvailability()
    {
        IsAvailable = _features.IsEnabled(FeatureNames.DailyLog);
        IsStandalone = IsAvailable && !_features.IsEnabled(FeatureNames.Diary);
    }

    /// <summary>Reads today's entries again and chooses the state and the invitation; does nothing while the daily log is off.</summary>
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
        var resolved = TodayCardState.NoNote;
        try
        {
            var result = await _dataPool.GetDayAsync(today);
            if (result.IsComplete)
            {
                resolved = TodayCardStateResolver.Resolve(result.Entries, today);
            }
            else if (TodayCardStateResolver.Resolve(result.Entries, today) is var partial && partial != TodayCardState.Empty)
            {
                // A source that failed may hold entries, so an empty day is never claimed from an incomplete read.
                resolved = partial;
            }
        }
        catch (Exception ex)
        {
            // The card is a friendly extra: it falls back to the neutral invitation and the button keeps working.
            Logger.LogError(ex, "Reading today for the Today card failed");
        }

        if (version == _loadVersion)
        {
            State = resolved;
            UpdatePrompt();
        }
    }

    /// <summary>Opens "Was war heute wichtig?" to note something about today.</summary>
    [RelayCommand]
    private Task OpenNoteAsync() => RunSafeAsync(() => _navigation.GoToAsync(Routes.LogEvent));

    private DateOnly GetToday() => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    private void UpdatePrompt() => PromptText = _prompts.GetPrompt(State, GetToday());
}
