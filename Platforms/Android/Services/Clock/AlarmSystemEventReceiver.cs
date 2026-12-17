using Android.App;
using Android.Content;
using Erinnerfant.Services.Clock;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Clock;

/// <summary>
/// Schedules the alarms again after events that clear or shift them (issue #106): a restart, an app update, a change of
/// the system time or time zone, and a newly granted "Wecker und Erinnerungen" permission, which turns an inexact ring into
/// an exact one. These system broadcasts reach a manifest receiver even on Android 8+, so it must be exported; any other
/// sender can at most trigger a harmless recalculation.
/// </summary>
[BroadcastReceiver(Name = "at.erinnerfant.app.AlarmSystemEventReceiver", Exported = true)]
[IntentFilter([
    Intent.ActionBootCompleted,
    Intent.ActionMyPackageReplaced,
    Intent.ActionTimeChanged,
    Intent.ActionTimezoneChanged,
    AlarmManager.ActionScheduleExactAlarmPermissionStateChanged])]
public sealed class AlarmSystemEventReceiver : BroadcastReceiver
{
    /// <inheritdoc />
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action == Intent.ActionTimezoneChanged)
        {
            TimeZoneInfo.ClearCachedData();
        }

        var pending = GoAsync();
        _ = RescheduleAsync(intent?.Action, pending);
    }

    private static async Task RescheduleAsync(string? action, PendingResult? pending)
    {
        var services = IPlatformApplication.Current?.Services;
        try
        {
            if (services?.GetService<IAlarmService>() is { } alarms)
            {
                await alarms.RescheduleAsync().ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            // Never crash the process from a broadcast.
            services?.GetService<ILogger<AlarmSystemEventReceiver>>()?.LogError(ex, "Rescheduling the alarms after {Action} failed", action);
        }
        finally
        {
            pending?.Finish();
        }
    }
}
