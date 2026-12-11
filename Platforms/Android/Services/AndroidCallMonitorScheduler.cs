using Android.App.Job;
using Android.Content;
using Android.Provider;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Schedules <see cref="CallLogMonitorJobService"/> with the framework <see cref="JobScheduler"/>: a
/// persisted periodic job at the Android minimum of 15 minutes, plus (Android 7+) a job triggered by
/// changes of the call log that reacts within about a minute after a call ended.
/// </summary>
/// <remarks>
/// Content-triggered jobs are one-shot and cannot be persisted; the job re-arms them through
/// <see cref="ICallLogService.SyncMonitoringAsync"/> after every run, as does every app start.
/// </remarks>
public sealed class AndroidCallMonitorScheduler : ICallMonitorScheduler
{
    private const int PeriodicJobId = 41_001;
    private const int CallLogChangedJobId = 41_002;
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan Flex = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ChangeDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ChangeMaxDelay = TimeSpan.FromMinutes(1);

    private readonly ILogger<AndroidCallMonitorScheduler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCallMonitorScheduler"/> class.
    /// </summary>
    public AndroidCallMonitorScheduler(ILogger<AndroidCallMonitorScheduler> logger)
    {
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    /// <inheritdoc />
    public void Schedule()
    {
        var scheduler = GetScheduler();
        if (scheduler is null)
        {
            return;
        }

        var service = new ComponentName(AppContext, Java.Lang.Class.FromType(typeof(CallLogMonitorJobService)));

        // Re-scheduling an existing id would stop the job if it is running, so only missing jobs are added.
        if (!IsPending(scheduler, PeriodicJobId))
        {
            var periodic = new JobInfo.Builder(PeriodicJobId, service).SetPersisted(true)!;
            if (OperatingSystem.IsAndroidVersionAtLeast(24))
            {
                periodic.SetPeriodic((long)Period.TotalMilliseconds, (long)Flex.TotalMilliseconds);
            }
            else
            {
                periodic.SetPeriodic((long)Period.TotalMilliseconds);
            }

            ScheduleJob(scheduler, periodic.Build()!, "periodic");
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(24) && !IsPending(scheduler, CallLogChangedJobId))
        {
            var onChange = new JobInfo.Builder(CallLogChangedJobId, service)
                .AddTriggerContentUri(new JobInfo.TriggerContentUri(CallLog.Calls.ContentUri!, TriggerContentUriFlags.NotifyForDescendants))!
                .SetTriggerContentUpdateDelay((long)ChangeDelay.TotalMilliseconds)!
                .SetTriggerContentMaxDelay((long)ChangeMaxDelay.TotalMilliseconds)!
                .Build()!;
            ScheduleJob(scheduler, onChange, "call log change");
        }
    }

    /// <inheritdoc />
    public void Cancel()
    {
        var scheduler = GetScheduler();
        scheduler?.Cancel(PeriodicJobId);
        scheduler?.Cancel(CallLogChangedJobId);
    }

    private static JobScheduler? GetScheduler() =>
        AppContext.GetSystemService(Context.JobSchedulerService) as JobScheduler;

    private static bool IsPending(JobScheduler scheduler, int jobId) =>
        OperatingSystem.IsAndroidVersionAtLeast(24)
            ? scheduler.GetPendingJob(jobId) is not null
            : scheduler.AllPendingJobs.Any(job => job.Id == jobId);

    private void ScheduleJob(JobScheduler scheduler, JobInfo job, string kind)
    {
        try
        {
            if (scheduler.Schedule(job) != JobScheduler.ResultSuccess)
            {
                _logger.LogWarning("Scheduling the {Kind} call log check was refused", kind);
            }
        }
        catch (Java.Lang.Exception ex)
        {
            // E.g. a SecurityException for the content trigger; the periodic check still works.
            _logger.LogError(ex, "Scheduling the {Kind} call log check failed", kind);
        }
    }
}
