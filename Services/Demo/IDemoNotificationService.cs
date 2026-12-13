namespace Erinnerfant.Services.Demo;

/// <summary>
/// Demo notifications of the demo area (issue #73): clearly marked demo content shown through the real notification
/// pipeline (<see cref="Cards.ICardAlertService"/>), right away or after a short delay, without writing any user data.
/// </summary>
public interface IDemoNotificationService
{
    /// <summary>Shows a demo notification of <paramref name="kind"/> now or after <paramref name="delay"/>.</summary>
    /// <param name="kind">The kind of notification.</param>
    /// <param name="delay">The delay; zero or less shows it right away.</param>
    Task<DemoNotificationOutcome> TriggerAsync(DemoNotificationKind kind, TimeSpan delay);

    /// <summary>Shows a demo notification of <paramref name="kind"/> right away; also called once a delay has passed.</summary>
    /// <param name="kind">The kind of notification.</param>
    Task ShowAsync(DemoNotificationKind kind);
}
