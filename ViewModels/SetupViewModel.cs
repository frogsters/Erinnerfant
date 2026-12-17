using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The setup assistant (issue #117) in three steps: the primary user's name and exact date of birth (issues #85, #94), one
/// of four display packages, and whether Erinnerfant runs as home screen, in kiosk mode, both or neither. Nothing is
/// stored before the last step, so a setup left halfway is offered again on the next start. The date is chosen with the
/// date picker; its starting point is only a suggestion, so it counts only once the user has picked it.
/// </summary>
public partial class SetupViewModel : ViewModelBase
{
    /// <summary>The number of steps of the assistant.</summary>
    public const int StepCount = 3;

    private const int PersonalStep = 1;
    private const int PackageStep = 2;
    private const int HomeScreenStep = 3;

    private readonly IPersonRepository _people;
    private readonly ISettingsService _settings;
    private readonly IKioskService _kiosk;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _timeProvider;
    private bool _isLoading;
    private bool _isBirthDateChosen;
    private DisplayPackage _package;
    private HomeScreenMode _homeScreenMode;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private DateTime birthDate;

    [ObservableProperty]
    private string statusMessage = AppResources.SetupQuestion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(StepCaption),
        nameof(StepTitle),
        nameof(IsPersonalStep),
        nameof(IsPackageStep),
        nameof(IsHomeScreenStep),
        nameof(CanGoBack),
        nameof(NextButtonText))]
    private int currentStep = PersonalStep;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupViewModel"/> class.
    /// </summary>
    public SetupViewModel(
        IPersonRepository people,
        ISettingsService settings,
        IKioskService kiosk,
        INavigationService navigation,
        TimeProvider timeProvider,
        ILogger<SetupViewModel> logger)
        : base(logger)
    {
        _timeProvider = timeProvider;
        _people = people;
        _settings = settings;
        _kiosk = kiosk;
        _navigation = navigation;
        BirthDate = PlayerAge.SuggestedBirthDate(null, Today).ToDateTime(TimeOnly.MinValue);
        _isBirthDateChosen = false;

        var current = settings.Current;
        var matched = SetupPresets.MatchPackage(current);
        IsFineTuned = matched is null;
        _package = matched ?? DisplayPackage.LightlySupported;
        _homeScreenMode = SetupPresets.HomeScreenModeOf(current);

        PackageGroup = new(
            AppResources.SetupPackageTitle,
            _package,
            SetupPresets.Packages.Select(p => new Choice(PackageTitle(p), p)),
            value => SelectPackage((DisplayPackage)value),
            AppResources.SetupPackageIntro);
        HomeScreenGroup = new(
            AppResources.SetupHomeScreenTitle,
            _homeScreenMode,
            SetupPresets.HomeScreenModes.Select(m => new Choice(HomeScreenTitle(m), m)),
            value => SelectHomeScreenMode((HomeScreenMode)value),
            AppResources.SetupHomeScreenIntro);
    }

    /// <summary>Gets the earliest date the picker offers.</summary>
    public DateTime MinimumBirthDate => PlayerAge.EarliestBirthDate(Today).ToDateTime(TimeOnly.MinValue);

    /// <summary>Gets the latest date the picker offers.</summary>
    public DateTime MaximumBirthDate => PlayerAge.LatestBirthDate(Today).ToDateTime(TimeOnly.MinValue);

    /// <summary>Gets a value indicating whether the user has picked the date of birth, as opposed to the suggested start.</summary>
    public bool IsBirthDateChosen => _isBirthDateChosen;

    /// <summary>Gets the choice of the display package.</summary>
    public ChoiceGroupViewModel PackageGroup { get; }

    /// <summary>Gets the choice between home screen, kiosk mode, both and neither.</summary>
    public ChoiceGroupViewModel HomeScreenGroup { get; }

    /// <summary>Gets the chosen display package.</summary>
    public DisplayPackage Package => _package;

    /// <summary>Gets the chosen home screen mode.</summary>
    public HomeScreenMode HomeScreenMode => _homeScreenMode;

    /// <summary>Gets the explanation of the chosen package.</summary>
    public string PackageDescription => PackageHint(_package);

    /// <summary>Gets the explanation of the chosen home screen mode.</summary>
    public string HomeScreenDescription => HomeScreenHint(_homeScreenMode);

    /// <summary>
    /// Gets a value indicating whether the current settings were fine-tuned and match no package, so going on replaces
    /// them with the chosen package.
    /// </summary>
    public bool IsFineTuned { get; }

    /// <summary>Gets a value indicating whether the note about a missing kiosk mode is shown.</summary>
    public bool IsKioskUnsupported => !_kiosk.IsSupported;

    /// <summary>Gets the progress caption, e.g. "Schritt 2 von 3".</summary>
    public string StepCaption => string.Format(CultureInfo.CurrentCulture, AppResources.SetupStepFormat, CurrentStep, StepCount);

    /// <summary>Gets the title of the current step.</summary>
    public string StepTitle => CurrentStep switch
    {
        PackageStep => AppResources.SetupPackageTitle,
        HomeScreenStep => AppResources.SetupHomeScreenTitle,
        _ => AppResources.SetupPersonalTitle,
    };

    /// <summary>Gets a value indicating whether the name and date of birth are asked.</summary>
    public bool IsPersonalStep => CurrentStep == PersonalStep;

    /// <summary>Gets a value indicating whether the display package is chosen.</summary>
    public bool IsPackageStep => CurrentStep == PackageStep;

    /// <summary>Gets a value indicating whether home screen and kiosk mode are chosen.</summary>
    public bool IsHomeScreenStep => CurrentStep == HomeScreenStep;

    /// <summary>Gets a value indicating whether a previous step exists.</summary>
    public bool CanGoBack => CurrentStep > PersonalStep;

    /// <summary>Gets the caption of the button leading on: "Weiter", or "Fertig" in the last step.</summary>
    public string NextButtonText => CurrentStep == HomeScreenStep ? AppResources.SetupFinishButton : AppResources.SetupContinueButton;

    private DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    partial void OnBirthDateChanged(DateTime value)
    {
        if (!_isLoading)
        {
            _isBirthDateChosen = true;
            OnPropertyChanged(nameof(IsBirthDateChosen));
        }
    }

    /// <summary>Prefills the name and the date when the assistant is started again from the settings.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var person = await _people.GetPrimaryPersonAsync();
        if (person is null)
        {
            return;
        }

        _isLoading = true;
        try
        {
            UserName = person.Name;
            var known = PlayerAge.FromBirthDate(person.BirthDate, Today) is not null;
            BirthDate = known ? person.BirthDate!.Value.Date : PlayerAge.SuggestedBirthDate(person.BirthYear, Today).ToDateTime(TimeOnly.MinValue);
            _isBirthDateChosen = known;
            OnPropertyChanged(nameof(IsBirthDateChosen));
        }
        finally
        {
            _isLoading = false;
        }
    });

    /// <summary>Goes to the next step once the current one is complete, and stores everything after the last step.</summary>
    [RelayCommand]
    private Task NextAsync() => RunSafeAsync(async () =>
    {
        switch (CurrentStep)
        {
            case PersonalStep:
                if (ValidatePersonalStep())
                {
                    CurrentStep = PackageStep;
                }

                break;
            case PackageStep:
                CurrentStep = HomeScreenStep;
                break;
            default:
                await FinishAsync();
                break;
        }
    });

    /// <summary>Returns to the previous step without losing the choices made so far.</summary>
    /// <returns><see langword="true"/> if a previous step was shown; <see langword="false"/> in the first step.</returns>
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

        StatusMessage = AppResources.SetupQuestion;
        return true;
    }

    private async Task FinishAsync()
    {
        if (!ValidatePersonalStep())
        {
            CurrentStep = PersonalStep;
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

        var settings = SetupPresets.ApplyPackage(_settings.Current, _package);
        _settings.Save(SetupPresets.ApplyHomeScreenMode(settings, _homeScreenMode));
        Logger.LogInformation(
            "Setup assistant finished with package {Package} and home screen mode {HomeScreenMode}",
            _package,
            _homeScreenMode);

        await _navigation.GoToAsync(Routes.Main);
        StartHomeScreenMode();
    }

    /// <summary>
    /// Lets Android ask right away: for the home screen it opens the choice of the default home app, and the kiosk mode
    /// follows on the return; the kiosk mode alone pins at once. Without kiosk mode an active pinning ends.
    /// </summary>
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

    private void SelectPackage(DisplayPackage package)
    {
        _package = package;
        OnPropertyChanged(nameof(Package));
        OnPropertyChanged(nameof(PackageDescription));
    }

    private void SelectHomeScreenMode(HomeScreenMode mode)
    {
        _homeScreenMode = mode;
        OnPropertyChanged(nameof(HomeScreenMode));
        OnPropertyChanged(nameof(HomeScreenDescription));
    }

    private static string PackageTitle(DisplayPackage package) => package switch
    {
        DisplayPackage.StillFit => AppResources.SetupPackageStillFit,
        DisplayPackage.ClearlySupported => AppResources.SetupPackageClearlySupported,
        DisplayPackage.StronglySupported => AppResources.SetupPackageStronglySupported,
        _ => AppResources.SetupPackageLightlySupported,
    };

    private static string PackageHint(DisplayPackage package) => package switch
    {
        DisplayPackage.StillFit => AppResources.SetupPackageStillFitHint,
        DisplayPackage.ClearlySupported => AppResources.SetupPackageClearlySupportedHint,
        DisplayPackage.StronglySupported => AppResources.SetupPackageStronglySupportedHint,
        _ => AppResources.SetupPackageLightlySupportedHint,
    };

    private static string HomeScreenTitle(HomeScreenMode mode) => mode switch
    {
        HomeScreenMode.Launcher => AppResources.SetupHomeScreenLauncher,
        HomeScreenMode.Kiosk => AppResources.SetupHomeScreenKiosk,
        HomeScreenMode.LauncherAndKiosk => AppResources.SetupHomeScreenBoth,
        _ => AppResources.SetupHomeScreenNone,
    };

    private static string HomeScreenHint(HomeScreenMode mode) => mode switch
    {
        HomeScreenMode.Launcher => AppResources.SetupHomeScreenLauncherHint,
        HomeScreenMode.Kiosk => AppResources.SetupHomeScreenKioskHint,
        HomeScreenMode.LauncherAndKiosk => AppResources.SetupHomeScreenBothHint,
        _ => AppResources.SetupHomeScreenNoneHint,
    };
}
