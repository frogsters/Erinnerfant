using Erinnerfant.Models;
using Erinnerfant.Services.Cards;

namespace Erinnerfant.Tests;

internal sealed class FakeCardAlertService : ICardAlertService
{
    public bool IsAppInForeground { get; set; } = true;

    public int ToneCount { get; private set; }

    public List<ProactiveCard> Notifications { get; } = new();

    public List<Guid> Cancelled { get; } = new();

    public Exception? Failure { get; set; }

    public Task PlayToneAsync(CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        ToneCount++;
        return Task.CompletedTask;
    }

    public Task ShowNotificationAsync(ProactiveCard card)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        Notifications.Add(card);
        return Task.CompletedTask;
    }

    public void CancelNotification(Guid cardId) => Cancelled.Add(cardId);
}

internal sealed class FakeCardAlertCoordinator : ICardAlertCoordinator
{
    public bool IsFeedScrolling { get; private set; }

    public List<ProactiveCard> Announced { get; } = new();

    public List<Guid> Withdrawn { get; } = new();

    public List<bool> ScrollReports { get; } = new();

    public Task AnnounceAsync(ProactiveCard card, CancellationToken cancellationToken = default)
    {
        Announced.Add(card);
        return Task.CompletedTask;
    }

    public Task SetFeedScrollingAsync(bool isScrolling)
    {
        IsFeedScrolling = isScrolling;
        ScrollReports.Add(isScrolling);
        return Task.CompletedTask;
    }

    public void Withdraw(Guid cardId) => Withdrawn.Add(cardId);
}
