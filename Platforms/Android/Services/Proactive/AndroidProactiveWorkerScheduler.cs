using Android.App.Job;
using Android.Content;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Proactive;

/// <summary>
/// Schedules <see cref="ProactiveWorkerJobService"/> as a persisted periodic job of the framework <see cref="JobScheduler"/>
/// every <see cref="ProactiveWorkerOptions.Interval"/>, so the worker also wakes up while the app is closed and after a reboot.
/// </summary>
public sealed class AndroidProactiveWorkerScheduler : IProactiveWorkerScheduler
{
    private const int PeriodicJobId = 41_003;
    private static readonly TimeSpan Flex = TimeSpan.FromMinutes(15);

    private readonly ProactiveWorkerOptions _options;
    private readonly ILogger<AndroidProactiveWorkerScheduler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidProactiveWorkerScheduler"/> class.
    /// </summary>
    public AndroidProactiveWorkerScheduler(ProactiveWorkerOptions options, ILogger<AndroidProactiveWorkerScheduler> logger)
    {
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported => true;

    private static Context AppContext => AndroidApplication.Context;

    /// <inheritdoc />
    public void Schedule()
    {
        try
        {
            var scheduler = GetScheduler();

            // Re-scheduling an existing id would stop the job if it is running, so only a missing job is added.
            ProactiveAlarmScheduler.EnsureScheduled(_logger);
            if (scheduler is null || IsPending(scheduler))
            {
                return;
            }

            var service = new ComponentName(AppContext, Java.Lang.Class.FromType(typeof(ProactiveWorkerJobService)));
            var job = new JobInfo.Builder(PeriodicJobId, service).SetPersisted(true)!;
            if (OperatingSystem.IsAndroidVersionAtLeast(24))
            {
                job.SetPeriodic((long)_options.Interval.TotalMilliseconds, (long)Flex.TotalMilliseconds);
            }
            else
            {
                job.SetPeriodic((long)_options.Interval.TotalMilliseconds);
            }

            if (scheduler.Schedule(job.Build()!) != JobScheduler.ResultSuccess)
            {
                _logger.LogWarning("Scheduling the proactive worker was refused");
            }

            // Doze-resilient wake-up beside the periodic job (issue #33).
            ProactiveAlarmScheduler.EnsureScheduled(_logger);
        }
        catch (Java.Lang.Exception ex)
        {
            _logger.LogError(ex, "Scheduling the proactive worker failed");
        }
    }

    /// <inheritdoc />
    public void Cancel()
    {
        try
        {
            GetScheduler()?.Cancel(PeriodicJobId);
        }
        catch (Java.Lang.Exception ex)
        {
            _logger.LogError(ex, "Cancelling the proactive worker failed");
        }
    }

    private static JobScheduler? GetScheduler() =>
        AppContext.GetSystemService(Context.JobSchedulerService) as JobScheduler;

    private static bool IsPending(JobScheduler scheduler) =>
        OperatingSystem.IsAndroidVersionAtLeast(24)
            ? scheduler.GetPendingJob(PeriodicJobId) is not null
            : scheduler.AllPendingJobs.Any(job => job.Id == PeriodicJobId);
}
