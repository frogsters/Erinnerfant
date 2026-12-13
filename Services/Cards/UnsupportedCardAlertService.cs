using Erinnerfant.Models;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// <see cref="ICardAlertService"/> for platforms without card alerts yet: cards are only shown in the feed.
/// </summary>
public sealed class UnsupportedCardAlertService : ICardAlertService
{
    /// <inheritdoc />
    public bool IsAppInForeground => true;

    /// <inheritdoc />
    public Task PlayToneAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc />
    public Task ShowNotificationAsync(ProactiveCard card) => Task.CompletedTask;

    /// <inheritdoc />
    public void CancelNotification(ProactiveCard card)
    {
    }
}
