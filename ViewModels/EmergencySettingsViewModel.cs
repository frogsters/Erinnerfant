using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Emergency;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier settings of the help button: who is notified, the optional automatic call to the first emergency contact
/// and the location text message with its permission status and a test message (issue #51).
/// </summary>
public partial class EmergencySettingsViewModel : AdminViewModelBase
{
    private readonly IEmergencySettingsStore _settings;
    private readonly IPersonRepository _people;
    private readonly IEmergencyDialer _dialer;
    private readonly IEmergencyPushClient _push;
    private readonly INavigationService _navigation;
    private readonly IEmergencySmsSender _sms;
    private readonly IEmergencyLocationProvider _location;
    private readonly IAppSettingsLauncher _appSettings;
    private readonly EmergencyOptions _options;

    [ObservableProperty]
    private string contactName = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendTestSmsCommand))]
    private string phoneNumber = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SmsStatusText), nameof(IsSmsReady), nameof(IsSmsPermissionMissing), nameof(IsSmsStatusCalm))]
    [NotifyCanExecuteChangedFor(nameof(SendTestSmsCommand))]
    private EmergencySmsAvailability smsAvailability;

    [ObservableProperty]
    private bool showSmsRestrictedSettingsHint;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTestSmsResult))]
    private string? testSmsResult;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutoCallStatus), nameof(AutoCallButtonText), nameof(ShowCallPermissionHint))]
    private bool isAutoCallEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowCallPermissionHint))]
    private bool hasDirectCallPermission = true;

    [ObservableProperty]
    private string recipientsText = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencySettingsViewModel"/> class.
    /// </summary>
    public EmergencySettingsViewModel(
        IEmergencySettingsStore settings,
        IPersonRepository people,
        IEmergencyDialer dialer,
        IEmergencyPushClient push,
        IAdminSessionService adminSession,
        INavigationService navigation,
        ILogger<EmergencySettingsViewModel> logger,
        IEmergencySmsSender sms,
        IEmergencyLocationProvider location,
        IAppSettingsLauncher appSettings,
        EmergencyOptions options)
        : base(adminSession, logger)
    {
        _sms = sms;
        _location = location;
        _appSettings = appSettings;
        _options = options;
        smsAvailability = GetSmsAvailability();
        _settings = settings;
        _people = people;
        _dialer = dialer;
        _push = push;
        _navigation = navigation;
    }

    /// <summary>Gets a value indicating whether the note on the missing push backend is shown.</summary>
    public bool ShowPushHint => !_push.IsConfigured;

    /// <summary>Gets the description of the automatic call state.</summary>
    public string AutoCallStatus => IsAutoCallEnabled ? AppResources.EmergencyAutoCallOn : AppResources.EmergencyAutoCallOff;

    /// <summary>Gets the caption of the button switching the automatic call.</summary>
    public string AutoCallButtonText => IsAutoCallEnabled
        ? AppResources.EmergencyAutoCallDisableButton
        : AppResources.EmergencyAutoCallEnableButton;

    /// <summary>Gets a value indicating whether the hint that the dialer only opens is shown.</summary>
    public bool ShowCallPermissionHint => IsAutoCallEnabled && !HasDirectCallPermission;

    /// <summary>Gets the description of the location text message permission.</summary>
    public string SmsStatusText => SmsAvailability switch
    {
        EmergencySmsAvailability.Ready => AppResources.EmergencySmsStatusGranted,
        EmergencySmsAvailability.PermissionMissing => AppResources.EmergencySmsStatusMissing,
        _ => AppResources.EmergencySmsStatusUnsupported
    };

    /// <summary>Gets a value indicating whether the location text message goes out with every help request.</summary>
    public bool IsSmsReady => SmsAvailability == EmergencySmsAvailability.Ready;

    /// <summary>Gets a value indicating whether the permission and the buttons releasing it are shown.</summary>
    public bool IsSmsPermissionMissing => SmsAvailability == EmergencySmsAvailability.PermissionMissing;

    /// <summary>Gets a value indicating whether the status is shown without warning color (granted or unsupported).</summary>
    public bool IsSmsStatusCalm => !IsSmsPermissionMissing;

    /// <summary>Gets a value indicating whether a result of the test message is shown.</summary>
    public bool HasTestSmsResult => !string.IsNullOrEmpty(TestSmsResult);

    /// <summary>Loads the stored settings and the admin contacts that are notified.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        // Refreshed on every appearance, so returning from the app settings shows the released permission at once.
        RefreshSmsAvailability();
        var settings = await _settings.GetAsync();
        ContactName = settings.EmergencyContactName ?? string.Empty;
        PhoneNumber = settings.EmergencyPhoneNumber ?? string.Empty;
        IsAutoCallEnabled = settings.IsAutoCallEnabled;

        var admins = (await _people.GetPeopleAsync()).Where(p => p.Role == PersonRole.Admin).Select(p => p.Name).ToList();
        RecipientsText = admins.Count == 0
            ? AppResources.EmergencyRecipientsNone
            : string.Format(AppResources.EmergencyRecipientsFormat, string.Join(", ", admins));
    });

    /// <summary>Switches the automatic call; switching it on asks for the permission to call directly.</summary>
    [RelayCommand]
    private Task ToggleAutoCallAsync() => RunAdminAsync(async () =>
    {
        if (IsAutoCallEnabled)
        {
            IsAutoCallEnabled = false;
            return;
        }

        if (!EmergencyPhoneNumber.TryNormalize(PhoneNumber, out _))
        {
            ErrorMessage = string.IsNullOrWhiteSpace(PhoneNumber) ? AppResources.EmergencyPhoneRequired : AppResources.EmergencyPhoneInvalid;
            return;
        }

        HasDirectCallPermission = await _dialer.RequestCallPermissionAsync();

        // The location text message to the first contact goes out in parallel to the call (issues #33 and #51).
        // TODO (#33): Decide whether ACCESS_FINE_LOCATION should be requested during initial Setup or only when enabling the Help button.
        if (_sms is { IsSupported: true, HasPermission: false })
        {
            await _sms.RequestPermissionAsync();
            RefreshSmsAvailability();
        }

        IsAutoCallEnabled = true;
    });

    /// <summary>Asks for the permission to send text messages; a refusal shows how to release the restricted settings.</summary>
    [RelayCommand]
    private Task RequestSmsPermissionAsync() => RunAdminAsync(async () =>
    {
        var granted = await _sms.RequestPermissionAsync();
        RefreshSmsAvailability();
        ShowSmsRestrictedSettingsHint = !granted && IsSmsPermissionMissing;
        Logger.LogInformation("Text message permission requested, granted: {Granted}", granted);
    });

    /// <summary>Opens the system page of the app, where Android 13+ releases restricted settings of sideloaded apps.</summary>
    [RelayCommand]
    private Task OpenAppSettingsAsync() => RunAdminAsync(async () =>
    {
        if (!await _appSettings.OpenAsync())
        {
            ErrorMessage = AppResources.EmergencySmsOpenAppSettingsFailed;
        }
    });

    /// <summary>Sends a clearly marked test message with the current position to the entered emergency number.</summary>
    [RelayCommand(CanExecute = nameof(CanSendTestSms))]
    private Task SendTestSmsAsync() => RunAdminAsync(async () =>
    {
        if (!EmergencyPhoneNumber.TryNormalize(PhoneNumber, out var number))
        {
            TestSmsResult = string.IsNullOrWhiteSpace(PhoneNumber) ? AppResources.EmergencyPhoneRequired : AppResources.EmergencyPhoneInvalid;
            return;
        }

        RefreshSmsAvailability();
        if (SmsAvailability != EmergencySmsAvailability.Ready)
        {
            TestSmsResult = IsSmsPermissionMissing ? AppResources.EmergencyTestSmsPermissionMissing : AppResources.EmergencySmsStatusUnsupported;
            return;
        }

        TestSmsResult = AppResources.EmergencyTestSmsSending;
        var location = await GetLocationAsync();
        EmergencySmsSendResult result;
        try
        {
            using var timeout = new CancellationTokenSource(_options.TestSmsTimeout);
            result = await _sms.SendAsync(number, EmergencySmsText.CreateTest(location), timeout.Token);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Sending the test text message failed");
            result = new EmergencySmsSendResult(EmergencySmsSendStatus.Failed);
        }

        Logger.LogInformation("Test text message: {Status}, with position: {HasLocation}", result.Status, location is not null);
        TestSmsResult = DescribeTestResult(result, number, location is not null);
    });

    private bool CanSendTestSms() => SmsAvailability != EmergencySmsAvailability.Unsupported && !string.IsNullOrWhiteSpace(PhoneNumber);

    private void RefreshSmsAvailability()
    {
        SmsAvailability = GetSmsAvailability();
        if (IsSmsReady)
        {
            ShowSmsRestrictedSettingsHint = false;
        }
    }

    private EmergencySmsAvailability GetSmsAvailability()
    {
        if (!_sms.IsSupported)
        {
            return EmergencySmsAvailability.Unsupported;
        }

        return _sms.HasPermission ? EmergencySmsAvailability.Ready : EmergencySmsAvailability.PermissionMissing;
    }

    private async Task<EmergencyLocation?> GetLocationAsync()
    {
        try
        {
            return await _location.GetLocationAsync(_options.LocationTimeout);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Position for the test text message unavailable");
            return null;
        }
    }

    private static string DescribeTestResult(EmergencySmsSendResult result, string number, bool hasLocation)
    {
        var sent = string.Format(
            hasLocation ? AppResources.EmergencyTestSmsSentWithLocationFormat : AppResources.EmergencyTestSmsSentWithoutLocationFormat,
            number);
        return result.Status switch
        {
            EmergencySmsSendStatus.Sent => sent,
            EmergencySmsSendStatus.HandedToSystem => $"{sent} {AppResources.EmergencyTestSmsUnconfirmed}",
            EmergencySmsSendStatus.PermissionMissing => AppResources.EmergencyTestSmsPermissionMissing,
            EmergencySmsSendStatus.Unsupported => AppResources.EmergencySmsStatusUnsupported,
            EmergencySmsSendStatus.InvalidNumber => AppResources.EmergencyPhoneInvalid,
            EmergencySmsSendStatus.NoService => AppResources.EmergencyTestSmsNoService,
            _ => result.ErrorCode is { } code
                ? string.Format(AppResources.EmergencyTestSmsFailedWithCodeFormat, code)
                : AppResources.EmergencyTestSmsFailed
        };
    }

    /// <summary>Validates and stores the settings, then returns to the security settings.</summary>
    [RelayCommand]
    private Task SaveAsync() => RunAdminAsync(async () =>
    {
        string? normalized = null;
        if (!string.IsNullOrWhiteSpace(PhoneNumber))
        {
            if (!EmergencyPhoneNumber.TryNormalize(PhoneNumber, out var number))
            {
                ErrorMessage = AppResources.EmergencyPhoneInvalid;
                return;
            }

            normalized = number;
        }
        else if (IsAutoCallEnabled)
        {
            ErrorMessage = AppResources.EmergencyPhoneRequired;
            return;
        }

        await _settings.SaveAsync(new EmergencySettings
        {
            EmergencyContactName = string.IsNullOrWhiteSpace(ContactName) ? null : ContactName.Trim(),
            EmergencyPhoneNumber = normalized,
            IsAutoCallEnabled = IsAutoCallEnabled
        });
        Logger.LogInformation("Emergency settings saved, automatic call: {AutoCall}", IsAutoCallEnabled);
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task CancelAsync() => _navigation.GoBackAsync();
}
