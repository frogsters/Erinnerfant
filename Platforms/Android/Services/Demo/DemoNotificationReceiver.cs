using Android.Content;
using Android.OS;
using Erinnerfant.Services.Demo;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Demo;

/// <summary>
/// Shows a delayed demo notification when its alarm fires (issue #73), holding a short partial wake lock so the
/// notification reaches a locked device.
/// </summary>
[BroadcastReceiver(Name = "at.erinnerfant.app.DemoNotificationReceiver", Exported = false)]
public sealed class DemoNotificationReceiver : BroadcastReceiver
{
    /// <summary>Name of the intent extra holding the <see cref="DemoNotificationKind"/>.</summary>
    public const string KindExtra = "demoNotificationKind";

    private static readonly TimeSpan WakeLockTimeout = TimeSpan.FromSeconds(10);

    /// <inheritdoc />
    public override void OnReceive(Context? context, Intent? intent)
    {
        var kind = (DemoNotificationKind)(intent?.GetIntExtra(KindExtra, 0) ?? 0);
        var pending = GoAsync();
        _ = RunAsync(context, kind, pending);
    }

    private static async Task RunAsync(Context? context, DemoNotificationKind kind, PendingResult? pending)
    {
        var services = IPlatformApplication.Current?.Services;
        var logger = services?.GetService<ILogger<DemoNotificationReceiver>>();
        PowerManager.WakeLock? wakeLock = null;
        try
        {
            if (context?.GetSystemService(Context.PowerService) is PowerManager power)
            {
                wakeLock = power.NewWakeLock(WakeLockFlags.Partial, "Erinnerfant:DemoNotification");
                wakeLock?.SetReferenceCounted(false);
                wakeLock?.Acquire((long)WakeLockTimeout.TotalMilliseconds);
            }

            if (services?.GetService<IDemoNotificationService>() is { } notifications)
            {
                await notifications.ShowAsync(kind).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            // Never crash the process from a broadcast.
            logger?.LogError(ex, "Showing the demo notification {Kind} failed", kind);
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
                logger?.LogWarning(ex, "Releasing the demo wake lock failed");
            }

            wakeLock?.Dispose();
            pending?.Finish();
        }
    }
}
