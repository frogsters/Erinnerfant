using Erinnerfant.Models;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Platform side of the card alerts (issue #24): the deep foreground tone and the system notification in a dedicated
/// high-importance channel. The rules when to use which live in <see cref="CardAlertPolicy"/>.
/// </summary>
public interface ICardAlertService
{
    /// <summary>Gets a value indicating whether the app is currently visible to the user.</summary>
    bool IsAppInForeground { get; }

    /// <summary>Plays the loud, deep alert tone once.</summary>
    /// <param name="cancellationToken">Cancels waiting for the tone to start.</param>
    Task PlayToneAsync(CancellationToken cancellationToken = default);

    /// <summary>Shows <paramref name="card"/> as a system notification with sound and vibration.</summary>
    Task ShowNotificationAsync(ProactiveCard card);

    /// <summary>
    /// Removes the notification of <paramref name="card"/>, e.g. once it was dismissed or retired; a card without a
    /// notification is ignored. The notification is found by <see cref="CardNotificationIds"/>.
    /// </summary>
    void CancelNotification(ProactiveCard card);
}
