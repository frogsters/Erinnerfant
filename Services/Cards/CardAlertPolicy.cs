namespace Erinnerfant.Services.Cards;

/// <summary>
/// Pure rules how a new proactive card is announced (issue #24): in the background by a system notification; in the
/// foreground by a deep tone, never while the user scrolls the feed, and not at all when an admin muted it.
/// </summary>
public static class CardAlertPolicy
{
    /// <summary>Shortest time between two tones, so a batch of cards sounds once.</summary>
    public static readonly TimeSpan MinimumToneInterval = TimeSpan.FromSeconds(10);

    /// <summary>Decides how a newly published card is announced.</summary>
    /// <param name="isAppInForeground">Whether the app is visible.</param>
    /// <param name="isFeedScrolling">Whether the user is scrolling the card feed right now.</param>
    /// <param name="isToneMuted">Whether an admin muted the foreground tone.</param>
    public static CardAlertKind Decide(bool isAppInForeground, bool isFeedScrolling, bool isToneMuted)
    {
        if (!isAppInForeground)
        {
            return CardAlertKind.Notification;
        }

        if (isToneMuted)
        {
            return CardAlertKind.None;
        }

        return isFeedScrolling ? CardAlertKind.DeferredTone : CardAlertKind.Tone;
    }

    /// <summary>
    /// Gets a value indicating whether a card of <paramref name="cardType"/> may be announced by the card notification in
    /// the background. The call note reminder brings its own notification, demo hints only run in the foreground (issue #33).
    /// </summary>
    public static bool AllowsBackgroundNotification(Models.ProactiveCardType cardType) =>
        cardType is not (Models.ProactiveCardType.CallNote or Models.ProactiveCardType.Demo);

    /// <summary>Gets whether a tone may sound at <paramref name="nowUtc"/> after the last one at <paramref name="lastToneUtc"/>.</summary>
    public static bool IsToneDue(DateTimeOffset? lastToneUtc, DateTimeOffset nowUtc) =>
        lastToneUtc is null || nowUtc - lastToneUtc.Value >= MinimumToneInterval;
}
