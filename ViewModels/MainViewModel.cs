using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Start page (dashboard) view model: the greeting, the action to log what happened, the red help button, the
/// location tracking indicator and the optional diary widget. The full diary has its own page in the bottom
/// navigation.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly IPersonRepository _people;
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService _adminSession;
    private readonly IFeatureFlagService _features;
    private bool _setupOffered;

    [ObservableProperty]
    private bool isLogEventAvailable;

    [ObservableProperty]
    private bool isEmergencyHelpAvailable;

    [ObservableProperty]
    private string greeting = AppResources.MainGreeting;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    public MainViewModel(
        IPersonRepository people,
        INavigationService navigation,
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        TrackingIndicatorViewModel trackingIndicator,
        EmergencyHelpViewModel emergencyHelp,
        DiaryWidgetViewModel diaryWidget,
        ILogger<MainViewModel> logger)
        : base(logger)
    {
        TrackingIndicator = trackingIndicator;
        EmergencyHelp = emergencyHelp;
        DiaryWidget = diaryWidget;
        _people = people;
        _navigation = navigation;
        _adminSession = adminSession;
        _features = features;

        // The start page lives as long as the shell, so the subscription does not outlive it.
        _features.FlagsChanged += (_, _) => MainThread.BeginInvokeOnMainThread(RefreshFeatures);
        RefreshFeatures();
    }

    /// <summary>Gets the location tracking indicator, shown while positions are recorded.</summary>
    public TrackingIndicatorViewModel TrackingIndicator { get; }

    /// <summary>Gets the red help button with its undo countdown and confirmation.</summary>
    public EmergencyHelpViewModel EmergencyHelp { get; }

    /// <summary>Gets the optional diary widget with the summary of one day.</summary>
    public DiaryWidgetViewModel DiaryWidget { get; }

    /// <summary>Loads the greeting and the diary widget and delivers help requests kept offline.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var person = await _people.GetPrimaryPersonAsync();
        Greeting = person is null
            ? AppResources.MainGreeting
            : string.Format(AppResources.MainGreetingWithName, person.Name);

        if (person is null && !_setupOffered)
        {
            // Setup belongs to the admin tier: the caregiver unlocks it, or creates the admin PIN first.
            _setupOffered = true;
            if (_adminSession.IsAdminUnlocked)
            {
                await _navigation.GoToAsync(Routes.SettingsSetup);
            }
            else
            {
                await _navigation.PushAsync(Routes.PinEntry, PinEntryViewModel.CreateParameters(PinEntryMode.UnlockAdmin, Routes.SettingsSetup));
            }

            return;
        }

        RefreshFeatures();

        // Help requests kept offline are delivered as soon as the start page is opened again with internet.
        if (IsEmergencyHelpAvailable)
        {
            await EmergencyHelp.RetryQueuedAsync();
        }

        // The widget handles its own errors and stays hidden while the diary is off.
        await DiaryWidget.LoadCommand.ExecuteAsync(null);
    });

    private void RefreshFeatures()
    {
        IsLogEventAvailable = _features.IsEnabled(FeatureNames.DailyLog);
        IsEmergencyHelpAvailable = _features.IsEnabled(FeatureNames.EmergencyHelp);
        DiaryWidget.RefreshAvailability();
    }

    [RelayCommand]
    private Task GoToLogEventAsync() => _navigation.GoToAsync(Routes.LogEvent);
}
