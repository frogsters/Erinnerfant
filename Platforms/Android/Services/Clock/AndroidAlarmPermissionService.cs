using Android.App;
using Android.Content;
using Erinnerfant.Services.Clock;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidSettings = Android.Provider.Settings;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Clock;

/// <summary>
/// <see cref="IAlarmPermissionService"/> on Android (issue #106): notifications (the alarm sound in the background),
/// "Wecker und Erinnerungen" (<c>SCHEDULE_EXACT_ALARM</c>, Android 12+) and full-screen notifications
/// (<c>USE_FULL_SCREEN_INTENT</c>, user-granted on Android 14+).
/// </summary>
public sealed class AndroidAlarmPermissionService : IAlarmPermissionService
{
    private readonly ILogger<AndroidAlarmPermissionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAlarmPermissionService"/> class.
    /// </summary>
    public AndroidAlarmPermissionService(ILogger<AndroidAlarmPermissionService> logger)
    {
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    /// <summary>Gets whether exact alarms are allowed; always on Android 11.</summary>
    internal static bool CanScheduleExactAlarms(AlarmManager? alarms) =>
        !OperatingSystem.IsAndroidVersionAtLeast(31) || alarms?.CanScheduleExactAlarms() == true;

    /// <summary>Gets whether full-screen notifications are allowed; always before Android 14.</summary>
    internal static bool CanUseFullScreenIntent(Context context) =>
        !OperatingSystem.IsAndroidVersionAtLeast(34)
        || (context.GetSystemService(Context.NotificationService) as NotificationManager)?.CanUseFullScreenIntent() == true;

    /// <inheritdoc />
    public AlarmPermissionStatus GetStatus()
    {
        try
        {
            return new AlarmPermissionStatus(
                CanScheduleExactAlarms(AppContext.GetSystemService(Context.AlarmService) as AlarmManager),
                CanUseFullScreenIntent(AppContext),
                AndroidNotificationPermission.CanNotify(AppContext));
        }
        catch (Java.Lang.Exception ex)
        {
            _logger.LogWarning(ex, "Reading the alarm permissions failed");
            return AlarmPermissionStatus.Granted;
        }
    }

    /// <inheritdoc />
    public void OpenSettings()
    {
        var status = GetStatus();
        var package = AppContext.PackageName!;
        Intent? intent = null;
        if (!status.CanNotify)
        {
            intent = new Intent(AndroidSettings.ActionAppNotificationSettings).PutExtra(AndroidSettings.ExtraAppPackage, package);
        }
        else if (!status.CanRingExactly && OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            intent = new Intent(AndroidSettings.ActionRequestScheduleExactAlarm, AndroidUri.Parse($"package:{package}"));
        }
        else if (!status.CanShowFullScreen && OperatingSystem.IsAndroidVersionAtLeast(34))
        {
            intent = new Intent(AndroidSettings.ActionManageAppUseFullScreenIntent, AndroidUri.Parse($"package:{package}"));
        }

        if (intent is null)
        {
            return;
        }

        try
        {
            ExternalSystemUi.Begin();
            AppContext.StartActivity(intent.AddFlags(ActivityFlags.NewTask));
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            _logger.LogError(ex, "Opening the alarm permission settings failed");
        }
    }
}
