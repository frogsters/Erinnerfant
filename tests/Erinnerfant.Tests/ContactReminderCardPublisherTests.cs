using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class ContactReminderCardPublisherTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
    private readonly FakeContactReminders _reminders = new();
    private readonly FakeCardAlertCoordinator _alerts = new();
    private readonly CardService _cards;
    private readonly ContactReminderCardPublisher _publisher;

    public ContactReminderCardPublisherTests()
    {
        _cards = new CardService(_db.Cards, _alerts, _time, NullLogger<CardService>.Instance);
        _publisher = new ContactReminderCardPublisher(_reminders, _db.Contacts, _cards, _time, NullLogger<ContactReminderCardPublisher>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task PublishDue_CreatesOneCallCardPerContactWithPhoto()
    {
        var anna = await AddContactAsync("Anna Huber", "0664 1234567");
        _reminders.Reminders.Add(new ContactReminder(anna, "Anna Huber", "Ruf doch Anna wieder an.", "content://contacts/1/photo"));

        await _publisher.PublishDueAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardType.ContactReminder, card.CardType);
        Assert.Equal("Anna Huber", card.Title);
        Assert.Equal("Ruf doch Anna wieder an.", card.ShortText);
        Assert.Equal("content://contacts/1/photo", card.AvatarPath);
        Assert.Equal(Icons.Call, card.IconGlyph);
        Assert.Equal(ProactiveCardAction.Call, card.PrimaryAction);
        Assert.Equal("0664 1234567", card.PrimaryActionPayload);
        Assert.True(card.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Dismiss));
        Assert.True(card.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Info));
        Assert.Equal(ContactReminderCardPublisher.MaxCards, _reminders.LastMaxCount);
        Assert.Single(_alerts.Announced);
    }

    [Fact]
    public async Task PublishDue_WithoutPhoneNumber_HasNoCallAction()
    {
        var ben = Guid.NewGuid();
        _reminders.Reminders.Add(new ContactReminder(ben, "Ben", "Ruf doch Ben an."));

        await _publisher.PublishDueAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardAction.None, card.PrimaryAction);
        Assert.Null(card.PrimaryActionPayload);
    }

    [Fact]
    public async Task PublishDue_Again_UpdatesTheSameCardWithoutAnnouncingIt()
    {
        var anna = await AddContactAsync("Anna", "0664 1234567");
        _reminders.Reminders.Add(new ContactReminder(anna, "Anna", "Ruf doch Anna an."));

        await _publisher.PublishDueAsync();
        await _publisher.PublishDueAsync();

        Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Single(_alerts.Announced);
    }

    [Fact]
    public async Task DismissedReminder_StaysAwayForTheDayAndReturnsTheNextDay()
    {
        var anna = await AddContactAsync("Anna", "0664 1234567");
        _reminders.Reminders.Add(new ContactReminder(anna, "Anna", "Ruf doch Anna an."));
        await _publisher.PublishDueAsync();
        await _cards.DismissAsync(Assert.Single(await _cards.GetVisibleCardsAsync()).Id);

        await _publisher.PublishDueAsync();
        Assert.Empty(await _cards.GetVisibleCardsAsync());

        _time.Advance(TimeSpan.FromDays(1));
        await _publisher.PublishDueAsync();
        Assert.Single(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task ReminderNoLongerDue_RetiresItsCard()
    {
        var anna = await AddContactAsync("Anna", "0664 1234567");
        _reminders.Reminders.Add(new ContactReminder(anna, "Anna", "Ruf doch Anna an."));
        await _publisher.PublishDueAsync();

        _reminders.Reminders.Clear();
        await _publisher.PublishDueAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task FailingReminders_NeverThrow()
    {
        _reminders.Failure = new InvalidOperationException("broken");

        await _publisher.PublishDueAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public void SourceKey_NamesTheContactAndTheDay()
    {
        var id = Guid.Parse("8a3c1f2e-0000-4000-8000-000000000001");

        Assert.Equal("contact-reminder:8a3c1f2e000040008000000000000001:2026-12-11", ContactReminderCardPublisher.CreateSourceKey(id, new DateOnly(2026, 12, 11)));
    }

    private async Task<Guid> AddContactAsync(string name, string number)
    {
        var contact = new SocialContact
        {
            Id = Guid.NewGuid(),
            DeviceContactId = name,
            DisplayName = name,
            Group = ContactGroup.Family,
            CreatedAtUtc = _time.GetUtcNow().UtcDateTime,
            UpdatedAtUtc = _time.GetUtcNow().UtcDateTime
        };
        var phone = new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = number, MatchKey = PhoneNumberMatcher.GetMatchKey(number)! };
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, [phone])], []);
        return contact.Id;
    }
}
