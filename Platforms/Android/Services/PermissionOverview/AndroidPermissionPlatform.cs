using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Erinnerfant.Models.PermissionOverview;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Clock;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Emergency;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.PermissionOverview;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Power;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;
using MauiPermissions = Microsoft.Maui.ApplicationModel.Permissions;
using AndroidApplication = Android.App.Application;
using AndroidSettings = Android.Provider.Settings;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.PermissionOverview;

/// <summary>
/// <see cref="IPermissionPlatform"/> on Android (issue #124). It reuses the existing permission and role services
/// (<see cref="ILocationPermissionService"/>, <see cref="IContactPermissionService"/>, <see cref="ICallDetectionAccess"/>,
/// <see cref="IAlarmPermissionService"/>, <see cref="IBatteryOptimizationService"/>, <see cref="IActiveNotificationSource"/>,
/// <see cref="IDefaultDialerService"/>, <see cref="IKioskService"/>) instead of repeating their checks.
/// </summary>
public sealed class AndroidPermissionPlatform : IPermissionPlatform
{
    private readonly ILocationPermissionService _location;
    private readonly IContactPermissionService _contacts;
    private readonly IDeviceContactReader _contactReader;
    private readonly IDeviceContactWriter _contactWriter;
    private readonly IEmergencySmsSender _sms;
    private readonly ICallDetectionAccess _callDetection;
    private readonly ICallLogSource _callLogSource;
    private readonly IAlarmPermissionService _alarms;
    private readonly IBatteryOptimizationService _battery;
    private readonly IActiveNotificationSource _notificationAccess;
    private readonly IDefaultDialerService _dialer;
    private readonly IKioskService _kiosk;
    private readonly IAppSettingsLauncher _appSettings;
    private readonly ILogger<AndroidPermissionPlatform> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidPermissionPlatform"/> class.
    /// </summary>
    public AndroidPermissionPlatform(
        ILocationPermissionService location,
        IContactPermissionService contacts,
        IDeviceContactReader contactReader,
        IDeviceContactWriter contactWriter,
        IEmergencySmsSender sms,
        ICallDetectionAccess callDetection,
        ICallLogSource callLogSource,
        IAlarmPermissionService alarms,
        IBatteryOptimizationService battery,
        IActiveNotificationSource notificationAccess,
        IDefaultDialerService dialer,
        IKioskService kiosk,
        IAppSettingsLauncher appSettings,
        ILogger<AndroidPermissionPlatform> logger)
    {
        _location = location;
        _contacts = contacts;
        _contactReader = contactReader;
        _contactWriter = contactWriter;
        _sms = sms;
        _callDetection = callDetection;
        _callLogSource = callLogSource;
        _alarms = alarms;
        _battery = battery;
        _notificationAccess = notificationAccess;
        _dialer = dialer;
        _kiosk = kiosk;
        _appSettings = appSettings;
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public AppPermissionGrantState GetState(AppPermissionId id)
    {
        try
        {
            return ReadState(id);
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Reading the state of {Permission} failed", id);
            return AppPermissionGrantState.Denied;
        }
    }

    /// <inheritdoc />
    public bool CanRequestDirectly(AppPermissionId id) => id switch
    {
        AppPermissionId.Notifications => OperatingSystem.IsAndroidVersionAtLeast(33),
        AppPermissionId.ContactsRead or AppPermissionId.ContactsWrite or AppPermissionId.CallPhone
            or AppPermissionId.PhoneState or AppPermissionId.CallLog or AppPermissionId.SendSms or AppPermissionId.Calendar
            or AppPermissionId.LocationForeground or AppPermissionId.Microphone => true,
        AppPermissionId.LocationBackground => !OperatingSystem.IsAndroidVersionAtLeast(30),
        AppPermissionId.Bluetooth => OperatingSystem.IsAndroidVersionAtLeast(31),
        AppPermissionId.DefaultDialer => _dialer.IsSupported,
        AppPermissionId.CallScreening => _callDetection.IsSupported,
        _ => false,
    };

    /// <inheritdoc />
    public async Task RequestAsync(AppPermissionId id)
    {
        try
        {
            if (CanRequestDirectly(id))
            {
                await RequestRuntimeAsync(id).ConfigureAwait(false);
                return;
            }

            await OpenSettingsAsync(id).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting {Permission} failed", id);
        }
    }

    private AppPermissionGrantState ReadState(AppPermissionId id) => id switch
    {
        AppPermissionId.Notifications => ReadNotifications(),
        AppPermissionId.ContactsRead => Granted(_contactReader.HasAccess),
        AppPermissionId.ContactsWrite => Granted(_contactWriter.HasWriteAccess),
        AppPermissionId.CallPhone => Granted(IsGranted(Manifest.Permission.CallPhone)),
        AppPermissionId.PhoneState => Granted(_callDetection.CanTrackCallState),
        AppPermissionId.CallLog => Granted(_callLogSource.IsPermissionGranted),
        AppPermissionId.SendSms => Granted(_sms.HasPermission),
        AppPermissionId.Calendar => Granted(IsGranted(Manifest.Permission.ReadCalendar)),
        AppPermissionId.LocationForeground => ReadForegroundLocation(),
        AppPermissionId.LocationBackground => _location.GetState() switch
        {
            LocationPermissionState.Always => AppPermissionGrantState.Granted,
            _ => AppPermissionGrantState.Denied,
        },
        AppPermissionId.Microphone => Granted(IsGranted(Manifest.Permission.RecordAudio)),
        AppPermissionId.Bluetooth => !OperatingSystem.IsAndroidVersionAtLeast(31)
            ? AppPermissionGrantState.NotRequiredOnThisVersion
            : Granted(_location.HasBluetoothAccess),
        AppPermissionId.ExactAlarm => !OperatingSystem.IsAndroidVersionAtLeast(31)
            ? AppPermissionGrantState.NotRequiredOnThisVersion
            : Granted(_alarms.GetStatus().CanRingExactly),
        AppPermissionId.FullScreenIntent => !OperatingSystem.IsAndroidVersionAtLeast(34)
            ? AppPermissionGrantState.NotRequiredOnThisVersion
            : Granted(_alarms.GetStatus().CanShowFullScreen),
        AppPermissionId.BatteryOptimization => !_battery.IsSupported
            ? AppPermissionGrantState.NotRequiredOnThisVersion
            : Granted(_battery.IsIgnoringBatteryOptimizations()),
        AppPermissionId.NotificationListener => !_notificationAccess.IsSupported
            ? AppPermissionGrantState.Unsupported
            : Granted(_notificationAccess.HasAccess),
        AppPermissionId.DefaultDialer => !_dialer.IsSupported
            ? AppPermissionGrantState.Unsupported
            : Granted(_dialer.IsDefaultDialer),
        AppPermissionId.CallScreening => !_callDetection.IsSupported
            ? AppPermissionGrantState.Unsupported
            : Granted(_callDetection.IsCallScreeningRoleHeld),
        AppPermissionId.HomeLauncher => !_kiosk.IsSupported
            ? AppPermissionGrantState.Unsupported
            : Granted(_kiosk.IsDefaultHomeApp),
        _ => AppPermissionGrantState.Unsupported,
    };

    private AppPermissionGrantState ReadNotifications()
    {
        var permitted = !OperatingSystem.IsAndroidVersionAtLeast(33) || IsGranted(Manifest.Permission.PostNotifications);
        var enabled = NotificationManagerCompat.From(AppContext)?.AreNotificationsEnabled() == true;
        if (permitted && enabled)
        {
            return OperatingSystem.IsAndroidVersionAtLeast(33)
                ? AppPermissionGrantState.Granted
                : AppPermissionGrantState.NotRequiredOnThisVersion;
        }

        // Switched off in the system although the permission is granted (or not needed): partly available.
        return permitted ? AppPermissionGrantState.PartiallyGranted : AppPermissionGrantState.Denied;
    }

    private AppPermissionGrantState ReadForegroundLocation()
    {
        if (IsGranted(Manifest.Permission.AccessFineLocation))
        {
            return AppPermissionGrantState.Granted;
        }

        return IsGranted(Manifest.Permission.AccessCoarseLocation)
            ? AppPermissionGrantState.PartiallyGranted
            : AppPermissionGrantState.Denied;
    }

    private async Task RequestRuntimeAsync(AppPermissionId id)
    {
        var before = GetState(id);
        var rationaleBefore = ShowsRationale(id);
        switch (id)
        {
            case AppPermissionId.Notifications:
                await RequestAsync<MauiPermissions.PostNotifications>().ConfigureAwait(false);
                break;
            case AppPermissionId.ContactsRead:
                await _contacts.RequestAccessAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.ContactsWrite:
                await _contacts.RequestWriteAccessAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.CallPhone:
                await RequestAsync<MauiPermissions.Phone>().ConfigureAwait(false);
                break;
            case AppPermissionId.PhoneState:
                await _callDetection.RequestCallStateAccessAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.CallLog:
                // Google Play policy: READ_CALL_LOG is only asked while Erinnerfant holds ROLE_DIALER (issue #148). Without the
                // role the action asks for the phone app role first and continues only if it was granted.
                if (!_dialer.IsDefaultDialer && !await _dialer.RequestDefaultDialerAsync().ConfigureAwait(false))
                {
                    return;
                }

                await _callLogSource.RequestPermissionAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.SendSms:
                await _sms.RequestPermissionAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.Calendar:
                await RequestAsync<MauiPermissions.CalendarRead>().ConfigureAwait(false);
                break;
            case AppPermissionId.LocationForeground:
                await _location.RequestForegroundAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.LocationBackground:
                await _location.RequestBackgroundAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.Microphone:
                await RequestAsync<MauiPermissions.Microphone>().ConfigureAwait(false);
                break;
            case AppPermissionId.Bluetooth:
                await _location.RequestBluetoothAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.DefaultDialer:
                await _dialer.RequestDefaultDialerAsync().ConfigureAwait(false);
                return;
            case AppPermissionId.CallScreening:
                await _callDetection.RequestCallScreeningRoleAsync().ConfigureAwait(false);
                return;
        }

        // Permanently denied: Android shows no dialog any more, so the app info page is the only way to grant it.
        var after = GetState(id);
        if (before is AppPermissionGrantState.Denied && after is AppPermissionGrantState.Denied
            && !rationaleBefore && !ShowsRationale(id))
        {
            _logger.LogInformation("{Permission} seems permanently denied; opening the app settings", id);
            await _appSettings.OpenAsync().ConfigureAwait(false);
        }
    }

    private async Task OpenSettingsAsync(AppPermissionId id)
    {
        var package = AppContext.PackageName!;
        switch (id)
        {
            case AppPermissionId.Notifications:
                StartSettings(new Intent(AndroidSettings.ActionAppNotificationSettings)
                    .PutExtra(AndroidSettings.ExtraAppPackage, package));
                break;
            case AppPermissionId.LocationBackground:
                // Android 11+ grants "Immer zulassen" only on the app's location permission page.
                await _appSettings.OpenAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.ExactAlarm when OperatingSystem.IsAndroidVersionAtLeast(31):
                StartSettings(new Intent(AndroidSettings.ActionRequestScheduleExactAlarm, AndroidUri.Parse($"package:{package}")));
                break;
            case AppPermissionId.FullScreenIntent when OperatingSystem.IsAndroidVersionAtLeast(34):
                StartSettings(new Intent(AndroidSettings.ActionManageAppUseFullScreenIntent, AndroidUri.Parse($"package:{package}")));
                break;
            case AppPermissionId.BatteryOptimization:
                _kiosk.PrepareForExternalApp();
                await _battery.OpenOptimizationSettingsAsync().ConfigureAwait(false);
                break;
            case AppPermissionId.NotificationListener:
                _kiosk.PrepareForExternalApp();
                _notificationAccess.OpenAccessSettings();
                break;
            case AppPermissionId.HomeLauncher:
                _kiosk.PrepareForExternalApp();
                if (!_kiosk.TryOpenHomeSettings())
                {
                    await _appSettings.OpenAsync().ConfigureAwait(false);
                }

                break;
            default:
                await _appSettings.OpenAsync().ConfigureAwait(false);
                break;
        }
    }

    private void StartSettings(Intent intent)
    {
        try
        {
            _kiosk.PrepareForExternalApp();
            ExternalSystemUi.Begin();
            AppContext.StartActivity(intent.AddFlags(ActivityFlags.NewTask));
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Opening the system settings failed; opening the app info instead");
            _ = _appSettings.OpenAsync();
        }
    }

    private async Task RequestAsync<TPermission>()
        where TPermission : MauiPermissions.BasePermission, new()
    {
        ExternalSystemUi.Begin();
        var status = await MainThread.InvokeOnMainThreadAsync(MauiPermissions.RequestAsync<TPermission>).ConfigureAwait(false);
        _logger.LogInformation("{Permission} request: {Status}", typeof(TPermission).Name, status);
    }

    private bool ShowsRationale(AppPermissionId id)
    {
        var activity = Platform.CurrentActivity;
        var permission = id switch
        {
            AppPermissionId.Notifications => "android.permission.POST_NOTIFICATIONS",
            AppPermissionId.ContactsRead => Manifest.Permission.ReadContacts,
            AppPermissionId.ContactsWrite => Manifest.Permission.WriteContacts,
            AppPermissionId.CallPhone => Manifest.Permission.CallPhone,
            AppPermissionId.PhoneState => Manifest.Permission.ReadPhoneState,
            AppPermissionId.CallLog => Manifest.Permission.ReadCallLog,
            AppPermissionId.SendSms => Manifest.Permission.SendSms,
            AppPermissionId.Calendar => Manifest.Permission.ReadCalendar,
            AppPermissionId.LocationForeground => Manifest.Permission.AccessFineLocation,
            AppPermissionId.Microphone => Manifest.Permission.RecordAudio,
            AppPermissionId.Bluetooth => "android.permission.BLUETOOTH_CONNECT",
            _ => null,
        };

        try
        {
            return activity is not null && permission is not null && ActivityCompat.ShouldShowRequestPermissionRationale(activity, permission);
        }
        catch (Java.Lang.Exception)
        {
            return false;
        }
    }

    private static bool IsGranted(string permission) =>
        ContextCompat.CheckSelfPermission(AppContext, permission) == Permission.Granted;

    private static AppPermissionGrantState Granted(bool granted) =>
        granted ? AppPermissionGrantState.Granted : AppPermissionGrantState.Denied;
}
