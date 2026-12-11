using Android.App;
using Android.App.Job;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Background job running <see cref="ICallLogService.CheckForNewCallAsync"/>, scheduled by
/// <see cref="AndroidCallMonitorScheduler"/>. It also runs while the app is closed; Android then starts
/// only the process with its services, never the UI.
/// </summary>
[Service(
    Name = "at.erinnerfant.app.CallLogMonitorJobService",
    Permission = "android.permission.BIND_JOB_SERVICE",
    Exported = false)]
public sealed class CallLogMonitorJobService : JobService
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
        _ = RunAsync(@params, services, _cancellation.Token);
        return true;
    }

    /// <inheritdoc />
    public override bool OnStopJob(JobParameters? @params)
    {
        _cancellation?.Cancel();

        // The periodic job runs again anyway; the change-triggered one is re-armed on the next run or app start.
        return false;
    }

    private async Task RunAsync(JobParameters parameters, IServiceProvider services, CancellationToken cancellationToken)
    {
        var logger = services.GetService<ILogger<CallLogMonitorJobService>>();
        var callLog = services.GetService<ICallLogService>();
        try
        {
            if (callLog is not null)
            {
                var result = await callLog.CheckForNewCallAsync(cancellationToken).ConfigureAwait(false);
                logger?.LogDebug("Background call check finished: {Status}", result.Status);
            }
        }
        catch (OperationCanceledException)
        {
            logger?.LogDebug("Background call check was stopped by the system");
        }
        catch (Exception ex)
        {
            // Never crash the process from a background job.
            logger?.LogError(ex, "Background call check failed");
        }
        finally
        {
            JobFinished(parameters, wantsReschedule: false);
        }

        // Only after JobFinished: re-scheduling a running job id would stop it.
        if (callLog is not null && !cancellationToken.IsCancellationRequested)
        {
            await callLog.SyncMonitoringAsync().ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public override void OnDestroy()
    {
        _cancellation?.Dispose();
        _cancellation = null;
        base.OnDestroy();
    }
}
