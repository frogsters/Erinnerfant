using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Caregiver-friendly 7-step setup assistant (issue #129): welcome with Eli, name &amp; birth date,
/// 5-area capability assessment with live mini start-page preview, 4 visual home screen mode cards,
/// skippable emergency contact, skippable caregiver PIN, and permissions hint before launch.
/// </summary>
public partial class SetupViewModel : ViewModelBase
{
    /// <summary>Query parameter key to open the assistant in standalone capability reassessment mode.</summary>
    public const string ModeQueryKey = "mode";

    /// <summary>Query parameter value opening only the capability assessment step from settings.</summary>
    public const string CapabilitiesOnlyMode = "capabilities";

    /// <summary>Query parameter value opening the one-time re-run of setup after an update (issue #129).</summary>
    public const string ReonboardingMode = "reonboarding";

    /// <summary>The total number of steps in the full setup assistant.</summary>
    public const int StepCount = 7;

    /// <summary>Step 1: Welcome with Eli, purpose, family note and feedback link.</summary>
    public const int WelcomeStep = 1;

    /// <summary>Step 2: Primary user name and date of birth.</summary>
    public const int PersonalStep = 2;

    /// <summary>Step 3: Five-area everyday capability assessment with live start-page preview.</summary>
    public const int CapabilitiesStep = 3;

    /// <summary>Step 4: Visual home screen mode cards.</summary>
    public const int HomeScreenStep = 4;

    /// <summary>Step 5: Optional emergency contact and help button setup.</summary>
    public const int EmergencyStep = 5;

    /// <summary>Step 6: Optional 4-digit caregiver PIN setup.</summary>
    public const int AdminPinStep = 6;

    /// <summary>Step 7: Permissions overview hint and launch.</summary>
    public const int PermissionsStep = 7;

    private readonly IPersonRepository _people;
    private readonly ISettingsService _settings;
    private readonly IKioskService _kiosk;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _timeProvider;
    private readonly ICapabilityProfileMapper _capabilityMapper;
    private readonly ICapabilityProfileStore? _capabilityStore;
    private readonly IHomeWidgetLayoutRepository? _widgetLayout;
    private readonly IDialogService? _dialogs;
    private readonly IDashboardSectionOrderService? _sectionOrder;
    private readonly IDashboardWidgetSettingsService? _dashboardWidgets;
    private readonly IEmergencySettingsStore? _emergencyStore;
    private readonly ISecurityService? _security;
    private readonly IEmailLauncher? _email;
    private readonly ISetupReonboardingStore? _reonboarding;
    private readonly IDefaultDialerService? _defaultDialer;
    private readonly ICallLogSource? _callLogSource;
    private readonly ICallLogService? _callLog;

    private CapabilityProfile? _prefilledProfile;
    private bool _hasLoaded;

    private bool _isLoading;
    private bool _isBirthDateChosen;
    private bool _hasUserChosenHomeScreenMode;
    private bool _useAsPhoneApp;
    private CapabilityProfile _profile;
    private HomeScreenMode _homeScreenMode;
    private AppSettings _previewSettings;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private DateTime birthDate;

    [ObservableProperty]
    private string statusMessage = AppResources.SetupPersonalIntro;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFeedbackStatus))]
    private string? feedbackStatus;

    [ObservableProperty]
    private string emergencyContactName = string.Empty;

    [ObservableProperty]
    private string emergencyPhoneNumber = string.Empty;

    [ObservableProperty]
    private bool emergencyAutoCall;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeepsExistingAdminPin), nameof(ShowsAdminPinEntry), nameof(CanSkipStep))]
    private bool hasExistingAdminPin;

    [ObservableProperty]
    private string adminPin = string.Empty;

    [ObservableProperty]
    private string adminPinConfirm = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPinError))]
    private string? pinErrorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(StepCaption),
        nameof(StepTitle),
        nameof(StepProgress),
        nameof(IsWelcomeStep),
        nameof(IsPersonalStep),
        nameof(IsCapabilitiesStep),
        nameof(IsHomeScreenStep),
        nameof(IsEmergencyStep),
        nameof(IsAdminPinStep),
        nameof(IsPermissionsStep),
        nameof(CanGoBack),
        nameof(CanSkipStep),
        nameof(KeepsExistingAdminPin),
        nameof(ShowsAdminPinEntry),
        nameof(NextButtonText))]
    private int currentStep = WelcomeStep;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(ShowsProgress),
        nameof(CanGoBack),
        nameof(NextButtonText))]
    private bool isCapabilityOnlyMode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeepsExistingAdminPin), nameof(ShowsAdminPinEntry), nameof(CanSkipStep))]
    private bool isReonboardingMode;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupViewModel"/> class.
    /// </summary>
    public SetupViewModel(
        IPersonRepository people,
        ISettingsService settings,
        IKioskService kiosk,
        INavigationService navigation,
        TimeProvider timeProvider,
        ILogger<SetupViewModel> logger,
        ICapabilityProfileMapper? capabilityMapper = null,
        ICapabilityProfileStore? capabilityStore = null,
        IEmergencySettingsStore? emergencyStore = null,
        ISecurityService? security = null,
        IEmailLauncher? email = null,
        ISetupReonboardingStore? reonboarding = null,
        IDefaultDialerService? defaultDialer = null,
        ICallLogSource? callLogSource = null,
        ICallLogService? callLog = null,
        IHomeWidgetLayoutRepository? widgetLayout = null,
        IDialogService? dialogs = null,
        IDashboardSectionOrderService? sectionOrder = null,
        IDashboardWidgetSettingsService? dashboardWidgets = null)
        : base(logger)
    {
        _people = people;
        _settings = settings;
        _kiosk = kiosk;
        _navigation = navigation;
        _timeProvider = timeProvider;
        _capabilityMapper = capabilityMapper ?? new CapabilityProfileMapper();
        _capabilityStore = capabilityStore;
        _emergencyStore = emergencyStore;
        _security = security;
        _email = email;
        _reonboarding = reonboarding;
        _defaultDialer = defaultDialer;
        _callLogSource = callLogSource;
        _callLog = callLog;
        _widgetLayout = widgetLayout;
        _dialogs = dialogs;
        _sectionOrder = sectionOrder;
        _dashboardWidgets = dashboardWidgets;
        _useAsPhoneApp = defaultDialer?.IsDefaultDialer == true;

        BirthDate = PlayerAge.SuggestedBirthDate(null, Today).ToDateTime(TimeOnly.MinValue);
        _isBirthDateChosen = false;

        _profile = capabilityStore?.Current ?? new CapabilityProfile();
        _homeScreenMode = SetupPresets.HomeScreenModeOf(settings.Current);
        _hasUserChosenHomeScreenMode = _homeScreenMode != HomeScreenMode.None;
        _previewSettings = _capabilityMapper.Apply(settings.Current, _profile);

        CapabilityAreas =
        [
            new CapabilityAreaViewModel(
                AppResources.SetupCapVisionTitle,
                Icons.Visibility,
                _profile.Vision,
                AppResources.SetupCapVisionL0,
                AppResources.SetupCapVisionL1,
                AppResources.SetupCapVisionL2,
                level => UpdateProfile(_profile with { Vision = level })),
            new CapabilityAreaViewModel(
                AppResources.SetupCapHearingTitle,
                Icons.Hearing,
                _profile.Hearing,
                AppResources.SetupCapHearingL0,
                AppResources.SetupCapHearingL1,
                AppResources.SetupCapHearingL2,
                level => UpdateProfile(_profile with { Hearing = level })),
            new CapabilityAreaViewModel(
                AppResources.SetupCapDexterityTitle,
                Icons.TouchApp,
                _profile.Dexterity,
                AppResources.SetupCapDexterityL0,
                AppResources.SetupCapDexterityL1,
                AppResources.SetupCapDexterityL2,
                level => UpdateProfile(_profile with { Dexterity = level })),
            new CapabilityAreaViewModel(
                AppResources.SetupCapMemoryTitle,
                Icons.Quiz,
                _profile.Memory,
                AppResources.SetupCapMemoryL0,
                AppResources.SetupCapMemoryL1,
                AppResources.SetupCapMemoryL2,
                level => UpdateProfile(_profile with { Memory = level })),
            new CapabilityAreaViewModel(
                AppResources.SetupCapPhoneTitle,
                Icons.Smartphone,
                _profile.PhoneExperience,
                AppResources.SetupCapPhoneL0,
                AppResources.SetupCapPhoneL1,
                AppResources.SetupCapPhoneL2,
                level => UpdateProfile(_profile with { PhoneExperience = level })),
        ];

        HomeScreenCards =
        [
            new HomeScreenCardViewModel(
                HomeScreenMode.None,
                AppResources.SetupHomeModeNoneTitle,
                AppResources.SetupHomeModeNoneDesc,
                Icons.Apps,
                showsLauncherBar: false,
                showsPinBadge: false,
                SelectHomeScreenMode),
            new HomeScreenCardViewModel(
                HomeScreenMode.Launcher,
                AppResources.SetupHomeModeLauncherTitle,
                AppResources.SetupHomeModeLauncherDesc,
                Icons.Home,
                showsLauncherBar: true,
                showsPinBadge: false,
                SelectHomeScreenMode),
            new HomeScreenCardViewModel(
                HomeScreenMode.Kiosk,
                AppResources.SetupHomeModeKioskTitle,
                AppResources.SetupHomeModeKioskDesc,
                Icons.Kiosk,
                showsLauncherBar: false,
                showsPinBadge: true,
                SelectHomeScreenMode),
            new HomeScreenCardViewModel(
                HomeScreenMode.LauncherAndKiosk,
                AppResources.SetupHomeModeBothTitle,
                AppResources.SetupHomeModeBothDesc,
                Icons.Security,
                showsLauncherBar: true,
                showsPinBadge: true,
                SelectHomeScreenMode),
        ];

        RefreshHomeScreenCards();
    }

    /// <summary>Gets the five capability assessment areas in display order.</summary>
    public ObservableCollection<CapabilityAreaViewModel> CapabilityAreas { get; }

    /// <summary>Gets the four visual home screen mode cards.</summary>
    public ObservableCollection<HomeScreenCardViewModel> HomeScreenCards { get; }

    /// <summary>Gets the current capability profile.</summary>
    public CapabilityProfile CapabilityProfile => _profile;

    /// <summary>Gets the previewed settings resulting from <see cref="CapabilityProfile"/>.</summary>
    public AppSettings PreviewSettings => _previewSettings;

    /// <summary>Gets the chosen home screen mode.</summary>
    public HomeScreenMode HomeScreenMode => _homeScreenMode;

    /// <summary>Gets the earliest date the birth date picker offers.</summary>
    public DateTime MinimumBirthDate => PlayerAge.EarliestBirthDate(Today).ToDateTime(TimeOnly.MinValue);

    /// <summary>Gets the latest date the birth date picker offers.</summary>
    public DateTime MaximumBirthDate => PlayerAge.LatestBirthDate(Today).ToDateTime(TimeOnly.MinValue);

    /// <summary>Gets a value indicating whether the user has picked the date of birth.</summary>
    public bool IsBirthDateChosen => _isBirthDateChosen;

    /// <summary>Gets a value indicating whether <see cref="FeedbackStatus"/> is shown.</summary>
    public bool HasFeedbackStatus => !string.IsNullOrEmpty(FeedbackStatus);

    /// <summary>Gets a value indicating whether <see cref="PinErrorMessage"/> is shown.</summary>
    public bool HasPinError => !string.IsNullOrEmpty(PinErrorMessage);

    /// <summary>Gets a value indicating whether the device does not support pinning/kiosk mode.</summary>
    public bool IsKioskUnsupported => !_kiosk.IsSupported;

    /// <summary>Gets a value indicating whether the step progress indicator is visible.</summary>
    public bool ShowsProgress => !IsCapabilityOnlyMode;

    /// <summary>Gets the step progress from 0 to 1.</summary>
    public double StepProgress => (double)CurrentStep / StepCount;

    /// <summary>Gets the progress caption, e.g. "Schritt 2 von 7".</summary>
    public string StepCaption => string.Format(CultureInfo.CurrentCulture, AppResources.SetupStepFormat, CurrentStep, StepCount);

    /// <summary>Gets the title of the current step.</summary>
    public string StepTitle => CurrentStep switch
    {
        WelcomeStep => AppResources.SetupWelcomeTitle,
        PersonalStep => AppResources.SetupPersonalTitle,
        CapabilitiesStep => AppResources.SetupCapabilitiesTitle,
        HomeScreenStep => AppResources.SetupHomeModeTitle,
        EmergencyStep => AppResources.SetupEmergencyTitle,
        AdminPinStep => AppResources.SetupPinTitle,
        _ => AppResources.SetupPermissionsTitle,
    };

    /// <summary>Gets a value indicating whether Step 1 (Welcome) is active.</summary>
    public bool IsWelcomeStep => CurrentStep == WelcomeStep;

    /// <summary>Gets a value indicating whether Step 2 (Personal info) is active.</summary>
    public bool IsPersonalStep => CurrentStep == PersonalStep;

    /// <summary>Gets a value indicating whether Step 3 (Capabilities) is active.</summary>
    public bool IsCapabilitiesStep => CurrentStep == CapabilitiesStep;

    /// <summary>Gets a value indicating whether Step 4 (Home screen mode) is active.</summary>
    public bool IsHomeScreenStep => CurrentStep == HomeScreenStep;

    /// <summary>Gets a value indicating whether Step 5 (Emergency contact) is active.</summary>
    public bool IsEmergencyStep => CurrentStep == EmergencyStep;

    /// <summary>Gets a value indicating whether Step 6 (Caregiver PIN) is active.</summary>
    public bool IsAdminPinStep => CurrentStep == AdminPinStep;

    /// <summary>Gets a value indicating whether Step 7 (Permissions &amp; Start) is active.</summary>
    public bool IsPermissionsStep => CurrentStep == PermissionsStep;

    /// <summary>Gets a value indicating whether a previous step can be navigated to.</summary>
    public bool CanGoBack => !IsCapabilityOnlyMode && CurrentStep > WelcomeStep;

    /// <summary>Gets a value indicating whether the current step offers a Skip button.</summary>
    public bool CanSkipStep => !IsCapabilityOnlyMode && (CurrentStep == EmergencyStep || (CurrentStep == AdminPinStep && !KeepsExistingAdminPin));

    /// <summary>Gets a value indicating whether the re-run after an update shows an existing caregiver PIN as already set up.</summary>
    public bool KeepsExistingAdminPin => IsReonboardingMode && HasExistingAdminPin;

    /// <summary>Gets a value indicating whether the caregiver PIN entry fields are shown.</summary>
    public bool ShowsAdminPinEntry => !KeepsExistingAdminPin;

    /// <summary>
    /// Gets the caption of the primary footer button: "Weiter" on every step, "Los geht's" on the last step and
    /// "Einschätzung übernehmen" when only the capability assessment is re-run from the settings.
    /// </summary>
    public string NextButtonText => IsCapabilityOnlyMode
        ? AppResources.SetupCapabilitiesSaveButton
        : CurrentStep == PermissionsStep
            ? AppResources.SetupStartAppButton
            : AppResources.SetupContinueButton;

    /// <summary>Gets a short readable summary of the live preview settings.</summary>
    public string PreviewSummaryText => string.Format(
        CultureInfo.CurrentCulture,
        AppResources.SetupPreviewSummaryFormat,
        TextScaleLabel(_previewSettings.TextScale),
        _previewSettings.SimpleView ? AppResources.SetupPreviewViewSimple : AppResources.SetupPreviewViewNormal,
        HelpStyleLabel(_previewSettings.HelpButtonStyle));

    /// <summary>Gets a value indicating whether the mini preview shows Eli in the header.</summary>
    public bool PreviewShowsEli => _previewSettings.ShowTamagotchi;

    /// <summary>Gets a value indicating whether the mini preview shows the prominent red help strip.</summary>
    public bool PreviewHelpProminent => _previewSettings.HelpButtonStyle == HelpButtonStyle.Prominent;

    /// <summary>Gets a value indicating whether the mini preview shows the compact red help button in the header.</summary>
    public bool PreviewHelpCompact => _previewSettings.HelpButtonStyle == HelpButtonStyle.Compact;

    /// <summary>Gets a value indicating whether the mini preview highlights high contrast.</summary>
    public bool PreviewIsHighContrast => _previewSettings.Contrast == ContrastMode.High;

    /// <summary>Gets a value indicating whether the mini preview uses calm/simple layout.</summary>
    public bool PreviewIsSimple => _previewSettings.SimpleView;

    /// <summary>Gets the preview sample font size reflecting the resulting <see cref="TextScale"/>.</summary>
    public double PreviewSampleFontSize => _previewSettings.TextScale switch
    {
        TextScale.ExtraLarge => 15,
        TextScale.Large => 13,
        _ => 11,
    };

    private DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>Opens the view model for the one-time re-run of setup after an update, prefilled with the current settings.</summary>
    public void OpenReonboarding()
    {
        IsReonboardingMode = true;
        if (_hasLoaded)
        {
            // The query can arrive after the page has already loaded once.
            LoadCommand.Execute(null);
        }
    }

    /// <summary>Opens the view model in standalone capability reassessment mode (from Einstellungen → Einrichtung &amp; Test).</summary>
    public void OpenCapabilitiesOnly()
    {
        IsCapabilityOnlyMode = true;
        CurrentStep = CapabilitiesStep;
    }

    partial void OnBirthDateChanged(DateTime value)
    {
        if (!_isLoading)
        {
            _isBirthDateChosen = true;
            OnPropertyChanged(nameof(IsBirthDateChosen));
        }
    }

    /// <summary>Prefills existing person, emergency contact and PIN status when opened from settings.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        _isLoading = true;
        try
        {
            var person = await _people.GetPrimaryPersonAsync();
            if (person is not null)
            {
                UserName = person.Name;
                var known = PlayerAge.FromBirthDate(person.BirthDate, Today) is not null;
                BirthDate = known
                    ? person.BirthDate!.Value.Date
                    : PlayerAge.SuggestedBirthDate(person.BirthYear, Today).ToDateTime(TimeOnly.MinValue);
                _isBirthDateChosen = known;
                OnPropertyChanged(nameof(IsBirthDateChosen));
            }

            if (_emergencyStore is not null)
            {
                var emergency = await _emergencyStore.GetAsync();
                EmergencyContactName = emergency.EmergencyContactName ?? string.Empty;
                EmergencyPhoneNumber = emergency.EmergencyPhoneNumber ?? string.Empty;
                EmergencyAutoCall = emergency.IsAutoCallEnabled;
            }

            if (_security is not null)
            {
                HasExistingAdminPin = await _security.HasPinAsync(PinKind.Admin);
            }

            if (IsReonboardingMode && _capabilityStore is { HasSavedProfile: false })
            {
                // No assessment was saved before: estimate it from the current settings so the preview matches them.
                _profile = _capabilityMapper.DeriveFrom(_settings.Current);
                SyncCapabilityAreas();
                UpdateProfile(_profile);
            }

            if (IsReonboardingMode)
            {
                _prefilledProfile = _profile;
            }
        }
        finally
        {
            _isLoading = false;
            _hasLoaded = true;
        }
    });

    /// <summary>Opens a mail composer to <see cref="AppLinks.FeedbackEmail"/> for caregiver ideas and suggestions.</summary>
    [RelayCommand]
    private Task SendFeedbackAsync() => RunSafeAsync(async () =>
    {
        FeedbackStatus = null;
        if (_email is null || !await _email.ComposeAsync(AppLinks.FeedbackEmail, AppResources.SetupFeedbackSubject))
        {
            FeedbackStatus = AppResources.SetupFeedbackFailed;
        }
    });

    /// <summary>Accepts the capability assessment: saves &amp; closes in standalone mode, or advances to Step 4 in full setup.</summary>
    [RelayCommand]
    private Task AcceptCapabilitiesAsync() => RunSafeAsync(async () =>
    {
        if (IsCapabilityOnlyMode)
        {
            _capabilityStore?.Save(_profile);
            _settings.Save(_capabilityMapper.Apply(_settings.Current, _profile));
            await OfferHomeLayoutResetForCapabilityChangeAsync(_profile);
            await _navigation.GoBackAsync();
            return;
        }

        if (!_hasUserChosenHomeScreenMode)
        {
            _homeScreenMode = _capabilityMapper.SuggestHomeScreenMode(_profile);
        }

        RefreshHomeScreenCards();
        CurrentStep = HomeScreenStep;
    });

    /// <summary>Advances to the next step or finishes setup on the final step.</summary>
    [RelayCommand]
    private Task NextAsync() => RunSafeAsync(async () =>
    {
        switch (CurrentStep)
        {
            case WelcomeStep:
                CurrentStep = PersonalStep;
                break;
            case PersonalStep:
                if (ValidatePersonalStep())
                {
                    CurrentStep = CapabilitiesStep;
                }

                break;
            case CapabilitiesStep:
                await AcceptCapabilitiesAsync();
                break;
            case HomeScreenStep:
                CurrentStep = EmergencyStep;
                break;
            case EmergencyStep:
                CurrentStep = AdminPinStep;
                break;
            case AdminPinStep:
                if (ValidateAdminPinStep())
                {
                    CurrentStep = PermissionsStep;
                }

                break;
            default:
                await FinishAsync(openPermissions: false);
                break;
        }
    });

    /// <summary>Skips the current optional step (emergency contact or caregiver PIN).</summary>
    [RelayCommand]
    private void SkipStep()
    {
        if (CurrentStep == EmergencyStep)
        {
            EmergencyContactName = string.Empty;
            EmergencyPhoneNumber = string.Empty;
            EmergencyAutoCall = false;
            CurrentStep = AdminPinStep;
        }
        else if (CurrentStep == AdminPinStep)
        {
            AdminPin = string.Empty;
            AdminPinConfirm = string.Empty;
            PinErrorMessage = null;
            CurrentStep = PermissionsStep;
        }
    }

    /// <summary>Gets a value indicating whether the device offers the default phone app role (issue #132).</summary>
    public bool IsDialerRoleSupported => _defaultDialer?.IsSupported == true;

    /// <summary>Gets a value indicating whether Erinnerfant currently holds <c>ROLE_DIALER</c>.</summary>
    public bool IsDefaultDialer => _defaultDialer?.IsDefaultDialer == true;

    /// <summary>Gets a value indicating whether the selected home screen mode pins the app and thus requires <c>ROLE_DIALER</c>.</summary>
    public bool IsDialerRequired => SetupPresets.UsesKiosk(_homeScreenMode);

    /// <summary>Gets a value indicating whether the phone-app switch can be turned off.</summary>
    public bool CanToggleUseAsPhoneApp => !IsDialerRequired;

    /// <summary>Gets or sets whether Erinnerfant should be used as the phone app (optional normally, mandatory when pinned).</summary>
    public bool UseAsPhoneApp
    {
        get => IsDialerRequired || _useAsPhoneApp;
        set
        {
            if (IsDialerRequired || _useAsPhoneApp == value)
            {
                return;
            }

            _useAsPhoneApp = value;
            NotifyDialerStateChanged();
        }
    }

    /// <summary>Gets a value indicating whether the phone-app role should be requested because it is wanted or required and still missing.</summary>
    public bool NeedsDialerRole => IsDialerRoleSupported && UseAsPhoneApp && !IsDefaultDialer;

    /// <summary>Gets a value indicating whether the ready status of the phone-app role is shown.</summary>
    public bool ShowsDialerReady => IsDialerRoleSupported && UseAsPhoneApp && IsDefaultDialer;

    /// <summary>Gets the short one-line subtext of the phone-app card in step 4.</summary>
    public string SetupPhoneAppNotice => IsDialerRequired ? AppResources.SetupPhoneAppRequiredNotice : AppResources.SetupPhoneAppOptionalNotice;

    /// <summary>Requests <c>ROLE_DIALER</c> right inside setup, then requests <c>READ_CALL_LOG</c> and syncs call history if granted.</summary>
    [RelayCommand]
    private Task RequestDefaultDialerAsync() => RunSafeAsync(async () =>
    {
        await EnsureDialerRoleIfRequestedAsync();
        NotifyDialerStateChanged();
    });

    /// <summary>Saves setup and jumps directly to the central Android permissions overview.</summary>
    [RelayCommand]
    private Task OpenPermissionsAsync() => RunSafeAsync(() => FinishAsync(openPermissions: true));

    /// <summary>Returns to the previous step without losing any choices made so far.</summary>
    public bool TryGoBack()
    {
        if (!CanGoBack)
        {
            return false;
        }

        CurrentStep--;
        return true;
    }

    [RelayCommand]
    private void Back() => TryGoBack();

    private void UpdateProfile(CapabilityProfile next)
    {
        _profile = next;
        _previewSettings = _capabilityMapper.Apply(_settings.Current, _profile);
        OnPropertyChanged(nameof(CapabilityProfile));
        OnPropertyChanged(nameof(PreviewSettings));
        OnPropertyChanged(nameof(PreviewSummaryText));
        OnPropertyChanged(nameof(PreviewShowsEli));
        OnPropertyChanged(nameof(PreviewHelpProminent));
        OnPropertyChanged(nameof(PreviewHelpCompact));
        OnPropertyChanged(nameof(PreviewIsHighContrast));
        OnPropertyChanged(nameof(PreviewIsSimple));
        OnPropertyChanged(nameof(PreviewSampleFontSize));
        RefreshHomeScreenCards();
    }

    private void SelectHomeScreenMode(HomeScreenMode mode)
    {
        _homeScreenMode = mode;
        _hasUserChosenHomeScreenMode = true;
        OnPropertyChanged(nameof(HomeScreenMode));
        RefreshHomeScreenCards();
    }

    private void NotifyDialerStateChanged()
    {
        OnPropertyChanged(nameof(IsDefaultDialer));
        OnPropertyChanged(nameof(IsDialerRequired));
        OnPropertyChanged(nameof(CanToggleUseAsPhoneApp));
        OnPropertyChanged(nameof(UseAsPhoneApp));
        OnPropertyChanged(nameof(NeedsDialerRole));
        OnPropertyChanged(nameof(ShowsDialerReady));
        OnPropertyChanged(nameof(SetupPhoneAppNotice));
    }

    private async Task EnsureDialerRoleIfRequestedAsync()
    {
        if (_defaultDialer is null || !_defaultDialer.IsSupported)
        {
            return;
        }

        if (!_defaultDialer.IsDefaultDialer && !await _defaultDialer.RequestDefaultDialerAsync())
        {
            return;
        }

        _useAsPhoneApp = true;
        if (_callLogSource is { IsSupported: true, IsPermissionGranted: false })
        {
            await _callLogSource.RequestPermissionAsync();
        }

        if (_callLog is not null)
        {
            await _callLog.SyncCallHistoryAsync();
        }
    }

    private void RefreshHomeScreenCards()
    {
        var suggested = _capabilityMapper.SuggestHomeScreenMode(_profile);
        foreach (var card in HomeScreenCards)
        {
            card.IsSelected = card.Mode == _homeScreenMode;
            card.IsSuggested = card.Mode == suggested && suggested != HomeScreenMode.None;
        }

        NotifyDialerStateChanged();
    }

    private bool ValidatePersonalStep()
    {
        if (string.IsNullOrWhiteSpace(UserName))
        {
            StatusMessage = AppResources.SetupNameRequired;
            return false;
        }

        if (!_isBirthDateChosen || !PlayerAge.IsPlausibleBirthDate(DateOnly.FromDateTime(BirthDate), Today))
        {
            StatusMessage = AppResources.SetupBirthDateRequired;
            return false;
        }

        StatusMessage = AppResources.SetupPersonalIntro;
        return true;
    }

    private bool ValidateAdminPinStep()
    {
        PinErrorMessage = null;
        if (string.IsNullOrWhiteSpace(AdminPin) && string.IsNullOrWhiteSpace(AdminPinConfirm))
        {
            return true;
        }

        var pin = AdminPin.Trim();
        var confirm = AdminPinConfirm.Trim();
        if (pin.Length != 4 || !pin.All(char.IsDigit))
        {
            PinErrorMessage = AppResources.SetupPinInvalidMessage;
            return false;
        }

        if (!string.Equals(pin, confirm, StringComparison.Ordinal))
        {
            PinErrorMessage = AppResources.SetupPinMismatchMessage;
            return false;
        }

        return true;
    }

    private async Task FinishAsync(bool openPermissions)
    {
        if (!ValidatePersonalStep())
        {
            CurrentStep = PersonalStep;
            return;
        }

        if (!ValidateAdminPinStep())
        {
            CurrentStep = AdminPinStep;
            return;
        }

        var person = await _people.GetPrimaryPersonAsync() ?? new Person
        {
            Id = Guid.NewGuid(),
            IsPrimaryUser = true
        };
        person.Name = UserName.Trim();
        person.BirthDate = BirthDate.Date;
        person.BirthYear = null;
        await _people.SavePersonAsync(person);

        if (IsReonboardingMode && _prefilledProfile == _profile)
        {
            // Re-run after an update without changing the assessment: keep every display setting exactly as it was.
            _settings.Save(SetupPresets.ApplyHomeScreenMode(_settings.Current, _homeScreenMode));
        }
        else
        {
            _capabilityStore?.Save(_profile);
            var mapped = _capabilityMapper.Apply(_settings.Current, _profile);
            _settings.Save(SetupPresets.ApplyHomeScreenMode(mapped, _homeScreenMode));

            if (_widgetLayout is not null)
            {
                if (!await _widgetLayout.HasAnyAsync())
                {
                    await ApplyDefaultHomeLayoutAsync(_profile);
                }
                else if (IsReonboardingMode && _prefilledProfile != _profile)
                {
                    await OfferHomeLayoutResetForCapabilityChangeAsync(_profile);
                }
            }
        }

        if (_emergencyStore is not null && (!string.IsNullOrWhiteSpace(EmergencyContactName) || !string.IsNullOrWhiteSpace(EmergencyPhoneNumber)))
        {
            var existing = await _emergencyStore.GetAsync();
            existing.EmergencyContactName = string.IsNullOrWhiteSpace(EmergencyContactName) ? null : EmergencyContactName.Trim();
            existing.EmergencyPhoneNumber = string.IsNullOrWhiteSpace(EmergencyPhoneNumber) ? null : EmergencyPhoneNumber.Trim();
            existing.IsAutoCallEnabled = EmergencyAutoCall;
            await _emergencyStore.SaveAsync(existing);
        }

        if (_security is not null && !string.IsNullOrWhiteSpace(AdminPin))
        {
            await _security.SetPinAsync(PinKind.Admin, AdminPin.Trim());
        }

        MarkReonboardingDone();

        Logger.LogInformation(
            "Setup assistant finished with profile {Profile} and home screen mode {HomeScreenMode}",
            _profile,
            _homeScreenMode);

        if (openPermissions)
        {
            await _navigation.PushAsync(Routes.PermissionsSettings);
            return;
        }

        if (NeedsDialerRole)
        {
            await EnsureDialerRoleIfRequestedAsync();
        }

        await _navigation.GoToAsync(Routes.Main);
        StartHomeScreenMode();
    }

    /// <summary>Closes the one-time re-run after an update and keeps all previous settings unchanged.</summary>
    [RelayCommand]
    private Task KeepPreviousSettingsAsync() => RunSafeAsync(async () =>
    {
        MarkReonboardingDone();
        Logger.LogInformation("Re-run of the setup assistant closed; previous settings kept");
        await _navigation.GoToAsync(Routes.Main);
    });

    /// <summary>Sets the re-onboarding marker so the assistant is not offered again after this version.</summary>
    private async Task OfferHomeLayoutResetForCapabilityChangeAsync(CapabilityProfile nextProfile)
    {
        if (_widgetLayout is null || _dialogs is null)
        {
            return;
        }

        if (!await _widgetLayout.HasAnyAsync())
        {
            await ApplyDefaultHomeLayoutAsync(nextProfile);
            return;
        }

        var shouldReset = await _dialogs.ConfirmAsync(
            AppResources.CapabilityResetHomeTitle,
            AppResources.CapabilityResetHomeMessage,
            AppResources.CapabilityResetHomeConfirm,
            AppResources.CapabilityResetHomeKeep);
        if (shouldReset)
        {
            await ApplyDefaultHomeLayoutAsync(nextProfile);
        }
    }

    private async Task ApplyDefaultHomeLayoutAsync(CapabilityProfile profile)
    {
        if (_widgetLayout is null)
        {
            return;
        }

        var defaults = HomeWidgetDefaultLayouts.CreateForProfile(profile);
        await _widgetLayout.ReplaceAllAsync(defaults);

        if (_sectionOrder is not null)
        {
            var classicOrder = new List<DashboardSection>();
            foreach (var w in defaults)
            {
                var mapped = w.TypeKey switch
                {
                    HomeWidgetTypes.ContactsFavorites => (DashboardSection?)DashboardSection.Contacts,
                    HomeWidgetTypes.PlacesMyPlaces => DashboardSection.Places,
                    HomeWidgetTypes.ListsOpen => DashboardSection.Lists,
                    HomeWidgetTypes.AppointmentsUpcoming => DashboardSection.Appointments,
                    HomeWidgetTypes.GalleriesRotatingPhotos => DashboardSection.GalleryPhotos,
                    HomeWidgetTypes.AppsQuickLaunch => DashboardSection.Apps,
                    _ => null
                };
                if (mapped.HasValue && !classicOrder.Contains(mapped.Value))
                {
                    classicOrder.Add(mapped.Value);
                }
            }

            _sectionOrder.Save(classicOrder);
        }

        if (_dashboardWidgets is not null)
        {
            _dashboardWidgets.Save(_dashboardWidgets.Current with
            {
                ShowAppointmentsWidget = defaults.Any(w => w.TypeKey == HomeWidgetTypes.AppointmentsUpcoming && w.IsVisible),
                ShowListsSection = defaults.Any(w => w.TypeKey == HomeWidgetTypes.ListsOpen && w.IsVisible),
                ShowPlacesSection = defaults.Any(w => w.TypeKey == HomeWidgetTypes.PlacesMyPlaces && w.IsVisible),
                ShowGalleryWidget = defaults.Any(w => w.TypeKey == HomeWidgetTypes.GalleriesRotatingPhotos && w.IsVisible)
            });
        }
    }

    private void MarkReonboardingDone() => _reonboarding?.MarkCompleted();

    private void SyncCapabilityAreas()
    {
        var levels = new[] { _profile.Vision, _profile.Hearing, _profile.Dexterity, _profile.Memory, _profile.PhoneExperience };
        for (var i = 0; i < CapabilityAreas.Count && i < levels.Length; i++)
        {
            CapabilityAreas[i].Select(levels[i]);
        }
    }

    private void StartHomeScreenMode()
    {
        var kiosk = SetupPresets.UsesKiosk(_homeScreenMode);
        if (SetupPresets.UsesLauncher(_homeScreenMode) && !_kiosk.IsDefaultHomeApp)
        {
            if (kiosk)
            {
                _kiosk.RequestStartOnNextResume();
            }

            if (!_kiosk.TryOpenHomeSettings())
            {
                Logger.LogWarning("Opening the home app settings after the setup assistant failed");
            }
        }
        else if (kiosk)
        {
            _kiosk.TryStart();
        }
        else if (_kiosk.IsActive)
        {
            _kiosk.TryStop();
        }
    }

    private static string TextScaleLabel(TextScale scale) => scale switch
    {
        TextScale.ExtraLarge => AppResources.TextScaleExtraLarge,
        TextScale.Large => AppResources.TextScaleLarge,
        TextScale.Small => AppResources.TextScaleSmall,
        TextScale.ExtraSmall => AppResources.TextScaleExtraSmall,
        _ => AppResources.TextScaleNormal,
    };

    private static string HelpStyleLabel(HelpButtonStyle style) => style switch
    {
        HelpButtonStyle.Compact => AppResources.HelpButtonCompact,
        HelpButtonStyle.Hidden => AppResources.HelpButtonHidden,
        _ => AppResources.HelpButtonProminent,
    };
}

/// <summary>One capability assessment area (e.g. Seeing, Hearing) with three friendly everyday statements (issue #129).</summary>
public sealed class CapabilityAreaViewModel
{
    private readonly Action<CapabilityLevel> _onSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="CapabilityAreaViewModel"/> class.
    /// </summary>
    public CapabilityAreaViewModel(
        string title,
        string glyph,
        CapabilityLevel initial,
        string level0Label,
        string level1Label,
        string level2Label,
        Action<CapabilityLevel> onSelected)
    {
        Title = title;
        Glyph = glyph;
        _onSelected = onSelected;
        Options =
        [
            new CapabilityOptionViewModel(CapabilityLevel.Independent, level0Label, initial == CapabilityLevel.Independent, Select),
            new CapabilityOptionViewModel(CapabilityLevel.SomeSupport, level1Label, initial == CapabilityLevel.SomeSupport, Select),
            new CapabilityOptionViewModel(CapabilityLevel.StrongSupport, level2Label, initial == CapabilityLevel.StrongSupport, Select),
        ];
    }

    /// <summary>Gets the area title.</summary>
    public string Title { get; }

    /// <summary>Gets the Material Icons glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets the three everyday statements.</summary>
    public ObservableCollection<CapabilityOptionViewModel> Options { get; }

    /// <summary>Selects <paramref name="level"/> and notifies the parent view model.</summary>
    public void Select(CapabilityLevel level)
    {
        foreach (var option in Options)
        {
            option.IsSelected = option.Level == level;
        }

        _onSelected(level);
    }
}

/// <summary>One selectable everyday statement inside a <see cref="CapabilityAreaViewModel"/> (issue #129).</summary>
public sealed partial class CapabilityOptionViewModel : ObservableObject
{
    private readonly Action<CapabilityLevel> _select;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="CapabilityOptionViewModel"/> class.
    /// </summary>
    public CapabilityOptionViewModel(CapabilityLevel level, string label, bool isSelected, Action<CapabilityLevel> select)
    {
        Level = level;
        Label = label;
        this.isSelected = isSelected;
        _select = select;
    }

    /// <summary>Gets the capability level represented by this option.</summary>
    public CapabilityLevel Level { get; }

    /// <summary>Gets the everyday German statement.</summary>
    public string Label { get; }

    [RelayCommand]
    private void Select() => _select(Level);
}

/// <summary>One visual card for Step 4 (HomeScreenMode) in plain language (issue #129).</summary>
public sealed partial class HomeScreenCardViewModel : ObservableObject
{
    private readonly Action<HomeScreenMode> _select;

    [ObservableProperty]
    private bool isSelected;

    [ObservableProperty]
    private bool isSuggested;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeScreenCardViewModel"/> class.
    /// </summary>
    public HomeScreenCardViewModel(
        HomeScreenMode mode,
        string title,
        string description,
        string glyph,
        bool showsLauncherBar,
        bool showsPinBadge,
        Action<HomeScreenMode> select)
    {
        Mode = mode;
        Title = title;
        Description = description;
        Glyph = glyph;
        ShowsLauncherBar = showsLauncherBar;
        ShowsPinBadge = showsPinBadge;
        _select = select;
    }

    /// <summary>Gets the underlying <see cref="HomeScreenMode"/>.</summary>
    public HomeScreenMode Mode { get; }

    /// <summary>Gets the plain German title.</summary>
    public string Title { get; }

    /// <summary>Gets the plain German description.</summary>
    public string Description { get; }

    /// <summary>Gets the Material Icons glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets a value indicating whether the mini phone illustration highlights the home screen bar.</summary>
    public bool ShowsLauncherBar { get; }

    /// <summary>Gets a value indicating whether the mini phone illustration highlights the pin/lock badge.</summary>
    public bool ShowsPinBadge { get; }

    [RelayCommand]
    private void Select() => _select(Mode);
}
