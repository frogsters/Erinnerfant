using Android.App;
using Android.App.Job;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Proactive;

/// <summary>
/// Background job running <see cref="IProactiveWorkerService.RunAsync"/>, scheduled by
/// <see cref="AndroidProactiveWorkerScheduler"/>. While the app is closed, Android starts only the process with its
/// services, never the UI; new cards are then announced in the notification channel of the card system.
/// </summary>
[Service(
    Name = "at.erinnerfant.app.ProactiveWorkerJobService",
    Permission = "android.permission.BIND_JOB_SERVICE",
    Exported = false)]
public sealed class ProactiveWorkerJobService : JobService
{
    private CancellationTokenSource? _cancellation;

    /// <inheritdoc />
    public override bool OnStartJob(JobParameters? @params)
    {
        var services = IPlatformApplication.Current?.Services;
        if (@params is null || services is null)
        {
            return false;
        }

        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();

        // After a reboot the alarm is gone until the app starts; the persisted job brings it back (issue #33).
        ProactiveAlarmScheduler.EnsureScheduled();
        _ = RunAsync(@params, services, _cancellation.Token);
        return true;
    }

    /// <inheritdoc />
    public override bool OnStopJob(JobParameters? @params)
    {
        _cancellation?.Cancel();

        // The periodic job runs again anyway.
        return false;
    }

    /// <inheritdoc />
    public override void OnDestroy()
    {
        _cancellation?.Dispose();
        _cancellation = null;
        base.OnDestroy();
    }

    private async Task RunAsync(JobParameters parameters, IServiceProvider services, CancellationToken cancellationToken)
    {
        var logger = services.GetService<ILogger<ProactiveWorkerJobService>>();
        try
        {
            if (services.GetService<IProactiveWorkerService>() is { } worker)
            {
                var result = await worker.RunAsync(cancellationToken).ConfigureAwait(false);
                logger?.LogDebug("Background proactive run finished: {Outcome}", result.Outcome);
            }
        }
        catch (Exception ex)
        {
            // Never crash the process from a background job; the worker itself never throws.
            logger?.LogError(ex, "Background proactive run failed");
        }
        finally
        {
            JobFinished(parameters, wantsReschedule: false);
        }
    }
}
