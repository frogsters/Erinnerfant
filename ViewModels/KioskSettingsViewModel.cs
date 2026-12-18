using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the kiosk mode settings (issue #30): screen pinning on start, the optional home launcher and actions
/// to start or end the pinning right away, and whether Erinnerfant is the default phone app (issue #97). The page belongs to the
/// admin tier, so the admin PIN guards every switch.
/// </summary>
public partial class KioskSettingsViewModel : AdminViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly IKioskService _kiosk;
    private readonly IDefaultDialerService _defaultDialer;
    private readonly ICallLogSource? _callLogSource;
    private readonly ICallLogService? _callLog;

    /// <summary>
    /// Initializes a new instance of the <see cref="KioskSettingsViewModel"/> class.
    /// </summary>
    public KioskSettingsViewModel(
        ISettingsService settings,
        IKioskService kiosk,
        IDefaultDialerService defaultDialer,
        IAdminSessionService adminSession,
        ILogger<KioskSettingsViewModel> logger,
        ICallLogSource? callLogSource = null,
        ICallLogService? callLog = null)
        : base(adminSession, logger)
    {
        _settings = settings;
        _kiosk = kiosk;
        _defaultDialer = defaultDialer;
        _callLogSource = callLogSource;
        _callLog = callLog;
        var current = settings.Current;

        StartGroup = new(
            AppResources.KioskStartTitle,
            current.StartInKioskMode,
            PinningChoices(),
            value => Save(s => s with { StartInKioskMode = (bool)value }),
            AppResources.KioskStartHint,
            preferVisualCards: true);
        LauncherGroup = new(
            AppResources.KioskLauncherTitle,
            current.EnableHomeLauncher,
            HomeScreenChoices(),
            value => Save(s => s with { EnableHomeLauncher = (bool)value }),
            AppResources.KioskLauncherHint,
            preferVisualCards: true);
    }

    /// <summary>Gets the choice whether the app starts in kiosk mode.</summary>
    public ChoiceGroupViewModel StartGroup { get; }

    /// <summary>Gets the choice whether the app may serve as home app.</summary>
    public ChoiceGroupViewModel LauncherGroup { get; }

    /// <summary>Gets a value indicating whether the device supports the kiosk mode.</summary>
    public bool IsSupported => _kiosk.IsSupported;

    /// <summary>Gets a value indicating whether the note about a missing kiosk mode is shown.</summary>
    public bool IsUnsupported => !IsSupported;

    /// <summary>Gets a value indicating whether the app is pinned right now.</summary>
    public bool IsActive => _kiosk.IsActive;

    /// <summary>Gets the current state of the pinning as a sentence.</summary>
    public string StatusText => IsActive ? AppResources.KioskStatusActive : AppResources.KioskStatusInactive;

    /// <summary>Gets the caption of the button starting or ending the pinning.</summary>
    public string ToggleButtonText => IsActive ? AppResources.KioskStopNowButton : AppResources.KioskStartNowButton;

    /// <summary>Gets a value indicating whether the home launcher may be chosen, which needs the setting on.</summary>
    public bool CanChooseHome => IsSupported && _settings.Current.EnableHomeLauncher;

    /// <summary>Gets whether the app is the default home app, as a sentence.</summary>
    public string HomeStatusText => _kiosk.IsDefaultHomeApp ? AppResources.KioskHomeIsDefault : AppResources.KioskHomeIsNotDefault;

    /// <summary>Gets a value indicating whether the device lets apps become the default phone app.</summary>
    public bool IsDialerRoleSupported => _defaultDialer.IsSupported;

    /// <summary>Gets a value indicating whether Erinnerfant currently holds <c>ROLE_DIALER</c>.</summary>
    public bool IsDefaultDialer => _defaultDialer.IsDefaultDialer;

    /// <summary>Gets a value indicating whether the phone-app role is mandatory because the app is set to pin on start (issue #132).</summary>
    public bool IsDialerRequired => _settings.Current.StartInKioskMode;

    /// <summary>Gets a value indicating whether the mandatory phone-app role is still missing.</summary>
    public bool NeedsRequiredDialer => IsDialerRoleSupported && IsDialerRequired && !IsDefaultDialer;

    /// <summary>Gets a value indicating whether the "Erinnerfant als Telefon-App verwenden" switch can be toggled.</summary>
    public bool CanTogglePhoneAppSwitch => !IsDialerRequired || !IsDefaultDialer;

    /// <summary>Gets or sets the switch for using Erinnerfant as the device phone app (issue #132).</summary>
    public bool UseAsPhoneApp
    {
        get => _defaultDialer.IsDefaultDialer;
        set
        {
            if (value == _defaultDialer.IsDefaultDialer)
            {
                return;
            }

            if (!value && IsDialerRequired)
            {
                OnPropertyChanged(nameof(UseAsPhoneApp));
                return;
            }

            _ = ChangeDefaultDialerCommand.ExecuteAsync(null);
        }
    }

    /// <summary>Gets whether Erinnerfant is the default phone app, as a sentence.</summary>
    public string DialerStatusText =>
        _defaultDialer.IsDefaultDialer ? AppResources.KioskPhoneIsDefault : AppResources.KioskPhoneIsNotDefault;

    /// <summary>Gets the caption of the button that sets Erinnerfant as default phone app or changes it back.</summary>
    public string DialerButtonText =>
        _defaultDialer.IsDefaultDialer ? AppResources.KioskPhoneChangeButton : AppResources.KioskPhoneSetButton;

    /// <summary>Reads the current state again; called whenever the page appears, e.g. back from the system settings.</summary>
    [RelayCommand]
    private void Refresh() => NotifyStateChanged();

    /// <summary>Starts or ends the pinning right away.</summary>
    [RelayCommand]
    private Task ToggleAsync() => RunAdminAsync(() =>
    {
        var succeeded = IsActive ? _kiosk.TryStop() : _kiosk.TryStart();
        NotifyStateChanged();
        if (!succeeded)
        {
            ErrorMessage = AppResources.ErrorGeneric;
        }

        return Task.CompletedTask;
    });

    /// <summary>Opens the system settings for choosing the default home app.</summary>
    [RelayCommand]
    private Task ChooseHomeAsync() => RunAdminAsync(() =>
    {
        if (!_kiosk.TryOpenHomeSettings())
        {
            ErrorMessage = AppResources.ErrorGeneric;
        }

        return Task.CompletedTask;
    });

    /// <summary>
    /// Asks the system to make Erinnerfant the default phone app, or opens the default apps of the system settings to choose
    /// another one; Android offers no way back from the role request itself.
    /// </summary>
    [RelayCommand]
    private Task ChangeDefaultDialerAsync() => RunAdminAsync(async () =>
    {
        if (_defaultDialer.IsDefaultDialer)
        {
            if (!await _defaultDialer.OpenDefaultAppsSettingsAsync())
            {
                ErrorMessage = AppResources.ErrorGeneric;
            }
        }
        else
        {
            if (await _defaultDialer.RequestDefaultDialerAsync())
            {
                if (_callLogSource is { IsSupported: true, IsPermissionGranted: false })
                {
                    await _callLogSource.RequestPermissionAsync();
                }

                if (_callLog is not null)
                {
                    await _callLog.SyncCallHistoryAsync();
                }
            }
        }

        NotifyStateChanged();
    });

    private static Choice[] PinningChoices() =>
    [
        new(AppResources.KioskOff, false, Preview: ChoicePreview.ForPinning(false)),
        new(AppResources.KioskOn, true, Preview: ChoicePreview.ForPinning(true)),
    ];

    private static Choice[] HomeScreenChoices() =>
    [
        new(AppResources.KioskOff, false, Preview: ChoicePreview.ForHomeScreen(false)),
        new(AppResources.KioskOn, true, Preview: ChoicePreview.ForHomeScreen(true)),
    ];

    private void Save(Func<AppSettings, AppSettings> change)
    {
        if (!AdminSession.IsAdminUnlocked)
        {
            Logger.LogWarning("Saving the kiosk settings refused: admin tier is locked");
            return;
        }

        try
        {
            ErrorMessage = null;
            _settings.Save(change(_settings.Current));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the kiosk settings failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }

        NotifyStateChanged();
    }

    private void NotifyStateChanged()
    {
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(ToggleButtonText));
        OnPropertyChanged(nameof(CanChooseHome));
        OnPropertyChanged(nameof(HomeStatusText));
        OnPropertyChanged(nameof(IsDefaultDialer));
        OnPropertyChanged(nameof(IsDialerRequired));
        OnPropertyChanged(nameof(NeedsRequiredDialer));
        OnPropertyChanged(nameof(CanTogglePhoneAppSwitch));
        OnPropertyChanged(nameof(UseAsPhoneApp));
        OnPropertyChanged(nameof(DialerStatusText));
        OnPropertyChanged(nameof(DialerButtonText));
    }
}
