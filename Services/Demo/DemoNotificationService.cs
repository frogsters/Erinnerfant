using Erinnerfant.Services.Cards;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Demo;

/// <summary>
/// Default <see cref="IDemoNotificationService"/>. Delays go to the platform <see cref="IDemoNotificationScheduler"/>,
/// which survives a locked screen; without one, the delay runs in the app process.
/// </summary>
public sealed class DemoNotificationService : IDemoNotificationService
{
    private readonly ICardAlertService _alerts;
    private readonly IDemoNotificationScheduler? _scheduler;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DemoNotificationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoNotificationService"/> class.
    /// </summary>
    /// <param name="alerts">The real notification pipeline.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="scheduler">Wakes the app after a delay; <c>null</c> where the platform has none.</param>
    /// <param name="timeProvider">The clock; the system clock by default.</param>
    public DemoNotificationService(
        ICardAlertService alerts,
        ILogger<DemoNotificationService> logger,
        IDemoNotificationScheduler? scheduler = null,
        TimeProvider? timeProvider = null)
    {
        _alerts = alerts;
        _logger = logger;
        _scheduler = scheduler;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async Task<DemoNotificationOutcome> TriggerAsync(DemoNotificationKind kind, TimeSpan delay)
    {
        if (delay <= TimeSpan.Zero)
        {
            await ShowAsync(kind).ConfigureAwait(false);
            return DemoNotificationOutcome.Shown;
        }

        _logger.LogInformation("Demo notification {Kind} scheduled in {Delay}", kind, delay);
        if (_scheduler is not null)
        {
            _scheduler.Schedule(kind, delay);
        }
        else
        {
            _ = ShowLaterAsync(kind, delay);
        }

        return DemoNotificationOutcome.Scheduled;
    }

    /// <inheritdoc />
    public async Task ShowAsync(DemoNotificationKind kind)
    {
        var card = DemoNotifications.Create(kind, _timeProvider.GetUtcNow().UtcDateTime);
        _logger.LogInformation("Showing demo notification {Kind}", kind);
        await _alerts.ShowNotificationAsync(card).ConfigureAwait(false);
    }

    private async Task ShowLaterAsync(DemoNotificationKind kind, TimeSpan delay)
    {
        try
        {
            await Task.Delay(delay, _timeProvider).ConfigureAwait(false);
            await ShowAsync(kind).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // A demo must never take the app down; the admin simply tries again.
            _logger.LogError(ex, "Showing the delayed demo notification {Kind} failed", kind);
        }
    }
}
