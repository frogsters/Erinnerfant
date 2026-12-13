using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Demo;

/// <summary>
/// Builds the content of the demo notifications (issue #73): clearly marked demo texts that are never stored, so no real
/// task, appointment or statistic is touched.
/// </summary>
public static class DemoNotifications
{
    /// <summary>Prefix of the <see cref="ProactiveCard.SourceKey"/> of every demo notification.</summary>
    public const string SourceKeyPrefix = "demo-notification:";

    /// <summary>Gets the delays offered in the demo area: right away, after 5 and after 15 seconds.</summary>
    public static IReadOnlyList<TimeSpan> Delays { get; } = [TimeSpan.Zero, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];

    /// <summary>
    /// Creates the transient card a demo notification of <paramref name="kind"/> shows. It only feeds the notification
    /// pipeline and is never written to the card repository.
    /// </summary>
    /// <param name="kind">The kind of notification.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    public static ProactiveCard Create(DemoNotificationKind kind, DateTime nowUtc)
    {
        var isGentle = kind == DemoNotificationKind.GentleImpulse;
        return new ProactiveCard
        {
            Id = Guid.NewGuid(),
            SourceKey = SourceKeyPrefix + kind,

            // The type selects the real channel: check-ins use the calm chime, everything else the trumpet.
            CardType = isGentle ? ProactiveCardType.CheckIn : ProactiveCardType.Demo,
            Title = isGentle ? AppResources.DemoNotificationGentleTitle : AppResources.DemoNotificationReminderTitle,
            ShortText = isGentle ? AppResources.DemoNotificationGentleText : AppResources.DemoNotificationReminderText,
            IconGlyph = Icons.Notifications,
            Accent = ProactiveCardAccent.Primary,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Status = ProactiveCardStatus.Active
        };
    }
}
