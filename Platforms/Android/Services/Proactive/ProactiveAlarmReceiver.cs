using Android.App;
using Android.Content;
using Android.OS;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Proactive;

/// <summary>
/// Runs a proactive check when the Doze-resilient alarm fires, holding a short partial wake lock, and schedules the next
/// alarm (issue #33).
/// </summary>
[BroadcastReceiver(Name = "at.erinnerfant.app.ProactiveAlarmReceiver", Exported = false)]
public sealed class ProactiveAlarmReceiver : BroadcastReceiver
{
    private static readonly TimeSpan WakeLockTimeout = TimeSpan.FromSeconds(15);

    /// <inheritdoc />
    public override void OnReceive(Context? context, Intent? intent)
    {
        var pending = GoAsync();
        _ = RunAsync(context, pending);
    }

    private static async Task RunAsync(Context? context, PendingResult? pending)
    {
        var services = IPlatformApplication.Current?.Services;
        var logger = services?.GetService<ILogger<ProactiveAlarmReceiver>>();
        PowerManager.WakeLock? wakeLock = null;
        try
        {
            if (context?.GetSystemService(Context.PowerService) is PowerManager power)
            {
                wakeLock = power.NewWakeLock(WakeLockFlags.Partial, "Erinnerfant:ProactiveAlarm");
                wakeLock?.SetReferenceCounted(false);
                wakeLock?.Acquire((long)WakeLockTimeout.TotalMilliseconds);
            }

            if (services?.GetService<IProactiveWorkerService>() is { } worker)
            {
                using var cancellation = new CancellationTokenSource(WakeLockTimeout);
                var result = await worker.RunAsync(cancellation.Token).ConfigureAwait(false);
                logger?.LogDebug("Proactive alarm run finished: {Outcome}", result.Outcome);
            }
        }
        catch (Exception ex)
        {
            // Never crash the process from a broadcast; the next alarm runs anyway.
            logger?.LogError(ex, "Proactive alarm run failed");
        }
        finally
        {
            try
            {
                if (wakeLock?.IsHeld == true)
                {
                    wakeLock.Release();
                }
            }
            catch (Java.Lang.Exception ex)
            {
                logger?.LogWarning(ex, "Releasing the proactive wake lock failed");
            }

            wakeLock?.Dispose();
            ProactiveAlarmScheduler.ScheduleNext(logger);
            pending?.Finish();
        }
    }
}
