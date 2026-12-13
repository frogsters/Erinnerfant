using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Threading;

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

    public void CancelNotification(ProactiveCard card) => Cancelled.Add(card.Id);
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

    public void Withdraw(ProactiveCard card) => Withdrawn.Add(card.Id);
}

internal sealed class FakePhoneCallLauncher : IPhoneCallLauncher
{
    public List<string> Called { get; } = new();

    public bool Result { get; set; } = true;

    public Task<bool> CallAsync(string phoneNumber)
    {
        Called.Add(phoneNumber);
        return Task.FromResult(Result);
    }
}

/// <summary>Runs posted work inline, as the tests run on a single thread.</summary>
internal sealed class InlineUiDispatcher : IUiDispatcher
{
    public void Post(Action action) => action();
}

internal sealed class FakeContactReminders : IContactReminderService
{
    public List<ContactReminder> Reminders { get; } = new();

    public Exception? Failure { get; set; }

    public int LastMaxCount { get; private set; }

    public Task<IReadOnlyList<ContactReminder>> GetDueRemindersAsync(int maxCount, CancellationToken cancellationToken = default)
    {
        LastMaxCount = maxCount;
        return Failure is null
            ? Task.FromResult<IReadOnlyList<ContactReminder>>(Reminders.Take(maxCount).ToList())
            : Task.FromException<IReadOnlyList<ContactReminder>>(Failure);
    }
}

/// <summary>
/// <see cref="ICardRepository"/> in memory whose tasks complete synchronously, so card changes reach the feed
/// deterministically within the publishing call.
/// </summary>
internal sealed class InMemoryCardRepository : ICardRepository
{
    private readonly Dictionary<Guid, ProactiveCard> _cards = new();

    public Task SaveAsync(ProactiveCard card)
    {
        _cards[card.Id] = card;
        return Task.CompletedTask;
    }

    public Task<ProactiveCard?> GetAsync(Guid id) => Task.FromResult(_cards.GetValueOrDefault(id));

    public Task<ProactiveCard?> GetBySourceKeyAsync(string sourceKey) =>
        Task.FromResult(_cards.Values.FirstOrDefault(c => c.SourceKey == sourceKey));

    public Task<IReadOnlyList<ProactiveCard>> GetVisibleAsync(DateTime nowUtc) =>
        Task.FromResult<IReadOnlyList<ProactiveCard>>(_cards.Values.Where(c => c.IsVisibleAt(nowUtc)).OrderBy(c => c.CreatedAtUtc).ThenBy(c => c.Id).ToList());

    public Task<IReadOnlyList<ProactiveCard>> GetOpenByTypeAsync(ProactiveCardType cardType) =>
        Task.FromResult<IReadOnlyList<ProactiveCard>>(_cards.Values
            .Where(c => c.CardType == cardType && c.Status is ProactiveCardStatus.Active or ProactiveCardStatus.Parked)
            .ToList());

    public Task<IReadOnlyList<ProactiveCard>> GetDismissedSinceAsync(DateTime fromUtc) =>
        Task.FromResult<IReadOnlyList<ProactiveCard>>(_cards.Values
            .Where(c => c.Status == ProactiveCardStatus.Dismissed && c.UpdatedAtUtc >= fromUtc)
            .ToList());

    public Task<IReadOnlyList<ProactiveCard>> GetCompletedSinceAsync(DateTime fromUtc) =>
        Task.FromResult<IReadOnlyList<ProactiveCard>>(_cards.Values
            .Where(c => c.Status == ProactiveCardStatus.Completed && c.UpdatedAtUtc >= fromUtc)
            .ToList());
}
