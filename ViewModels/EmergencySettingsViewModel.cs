using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Emergency;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier settings of the help button: who is notified and the optional automatic call to the first
/// emergency contact.
/// </summary>
public partial class EmergencySettingsViewModel : AdminViewModelBase
{
    private readonly IEmergencySettingsStore _settings;
    private readonly IPersonRepository _people;
    private readonly IEmergencyDialer _dialer;
    private readonly IEmergencyPushClient _push;
    private readonly INavigationService _navigation;
    private readonly IEmergencySmsSender? _sms;

    [ObservableProperty]
    private string contactName = string.Empty;

    [ObservableProperty]
    private string phoneNumber = string.Empty;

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
        IEmergencySmsSender? sms = null)
        : base(adminSession, logger)
    {
        _sms = sms;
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

    /// <summary>Loads the stored settings and the admin contacts that are notified.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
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

        // The location text message to the first contact goes out before the call (issue #33).
        // TODO (#33): Decide whether ACCESS_FINE_LOCATION should be requested during initial Setup or only when enabling the Help button.
        if (_sms is { IsSupported: true, HasPermission: false })
        {
            await _sms.RequestPermissionAsync();
        }

        IsAutoCallEnabled = true;
    });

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
