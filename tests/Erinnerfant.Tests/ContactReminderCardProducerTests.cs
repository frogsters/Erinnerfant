using Erinnerfant.Models;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Proactive;

namespace Erinnerfant.Tests;

/// <summary>The contact reminder producer of the periodic worker (issue #22): one person per card, next-day exclusion and rotation.</summary>
public sealed class ContactReminderCardProducerTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 12, 11);
    private static readonly DateTime NowUtc = new(2026, 12, 11, 13, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();
    private readonly FakeContactReminders _reminders = new();
    private readonly FakeDataPoolService _pool = new();
    private readonly ContactReminderCardProducer _producer;

    public ContactReminderCardProducerTests()
    {
        _producer = new ContactReminderCardProducer(_reminders, _db.Contacts, _pool, new FixedRandomProvider(0.5));
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public void Producer_IsTheContactReminderStepOfThePipeline()
    {
        Assert.Equal(ProactiveCardType.ContactReminder, _producer.CardType);
        Assert.Equal(ProactiveProducerPriority.ContactReminders, _producer.Priority);
        Assert.True(ProactiveProducerPriority.Appointments < ProactiveProducerPriority.ContactReminders);
        Assert.True(ProactiveProducerPriority.ContactReminders < ProactiveProducerPriority.Movement);
    }

    [Fact]
    public async Task SeveralDueContacts_BecomeOneCardPerPerson()
    {
        var mama = await AddContactAsync("Mama", "+43 664 1234567");
        var anna = await AddContactAsync("Anna", number: null);
        var ben = await AddContactAsync("Ben", "0676 7654321");
        _reminders.Reminders.AddRange([Reminder(mama, "Mama"), Reminder(anna, "Anna"), Reminder(ben, "Ben")]);

        var production = await _producer.ProduceAsync(Context());

        Assert.Equal(3, production.Candidates.Count);
        Assert.Equal(3, production.Candidates.Select(c => c.Card.SourceKey).Distinct().Count());
        Assert.All(production.Candidates, c => Assert.Equal(ProactiveCardType.ContactReminder, c.Card.CardType));
        var card = production.Candidates.Single(c => c.SubjectId == mama).Card;
        Assert.Equal("Mama", card.Title);
        Assert.Equal("content://photos/Mama", card.AvatarPath);
        Assert.Equal(ProactiveCardAction.Call, card.PrimaryAction);
        Assert.Equal("+43 664 1234567", card.PrimaryActionPayload);
        Assert.Equal(ContactReminderCardProducer.CreateSourceKey(mama, Today), card.SourceKey);
        Assert.Equal(ProactiveCardAction.None, production.Candidates.Single(c => c.SubjectId == anna).Card.PrimaryAction);
        Assert.Equal(production.Candidates.Select(c => c.Card.SourceKey), production.CurrentSourceKeys);
    }

    [Fact]
    public async Task LongTexts_ArePreTruncatedAtAWordBoundary()
    {
        var id = Guid.NewGuid();
        var text = "Du hast Maximilian Alexander von Hohenberg seit drei Wochen nicht angerufen. Ruf doch mal wieder an, er freut sich.";
        _reminders.Reminders.Add(new ContactReminder(id, "Maximilian", text));

        var card = Assert.Single((await _producer.ProduceAsync(Context())).Candidates).Card;

        Assert.True(card.ShortText.Length <= CardText.DefaultMaxLength);
        Assert.EndsWith(CardText.Ellipsis, card.ShortText, StringComparison.Ordinal);
        Assert.Equal(CardText.PreTruncate(text), card.ShortText);
        Assert.Equal(text, card.DetailText);
    }

    [Theory]
    [InlineData(0, 60, 60, true)]
    [InlineData(-1, 60, 60, true)]
    [InlineData(-1, 59, 60, false)]
    [InlineData(-1, 30, 30, true)]
    [InlineData(-1, 29, 30, false)]
    [InlineData(-2, 600, 60, false)]
    public async Task AContactCalledYesterdayOrToday_RestsForTheDay(int dayOffset, int callSeconds, int minimumSeconds, bool excluded)
    {
        var mama = Guid.NewGuid();
        _reminders.Reminders.Add(new ContactReminder(mama, "Mama", "Ruf doch Mama an."));
        _pool.Add(Call(mama, Today.AddDays(dayOffset), callSeconds));

        var production = await _producer.ProduceAsync(Context(minimumSeconds));

        Assert.Equal(excluded, production.Candidates.Count == 0);
        Assert.Equal(excluded, production.CurrentSourceKeys.Count == 0);
    }

    [Fact]
    public async Task CallsExcludedFromScoringOrMissed_DoNotCountAsContacted()
    {
        var mama = Guid.NewGuid();
        var papa = Guid.NewGuid();
        _reminders.Reminders.AddRange([new ContactReminder(mama, "Mama", "Ruf doch Mama an."), new ContactReminder(papa, "Papa", "Ruf doch Papa an.")]);
        _pool.Add(Call(mama, Today, 300) with { IsExcludedFromScoring = true });
        _pool.Add(Call(papa, Today, 300) with { CallDirection = CallDirection.Missed });

        var production = await _producer.ProduceAsync(Context());

        Assert.Equal(2, production.Candidates.Count);
    }

    [Fact]
    public async Task ManuallyEnteredCalls_CountAsContacted()
    {
        var mama = Guid.NewGuid();
        _reminders.Reminders.Add(new ContactReminder(mama, "Mama", "Ruf doch Mama an."));
        _pool.Add(Call(mama, Today, 0) with { Duration = null, IsManualCall = true });

        Assert.Empty((await _producer.ProduceAsync(Context())).Candidates);
    }

    [Fact]
    public async Task ContactsSuggestedLately_ComeAfterTheOthers()
    {
        var anna = Guid.NewGuid();
        var ben = Guid.NewGuid();
        _reminders.Reminders.AddRange([new ContactReminder(anna, "Anna", "a"), new ContactReminder(ben, "Ben", "b")]);
        var recent = new[] { Delivery(anna, NowUtc.AddDays(-1)), Delivery(anna, NowUtc.AddDays(-2)) };

        var production = await _producer.ProduceAsync(Context(deliveries: recent));

        Assert.Equal(new[] { ben, anna }, production.Candidates.Select(c => c.SubjectId!.Value));
    }

    [Fact]
    public async Task FewDueContacts_VaryTheWordingForAContactSuggestedBefore()
    {
        var anna = Guid.NewGuid();
        _reminders.Reminders.Add(new ContactReminder(anna, "Anna", "Du hast Anna seit drei Wochen nicht angerufen."));

        var card = Assert.Single((await _producer.ProduceAsync(Context(deliveries: [Delivery(anna, NowUtc.AddDays(-1))]))).Candidates).Card;

        Assert.Contains("schon wieder", card.ShortText, StringComparison.Ordinal);
        Assert.Contains("Anna", card.ShortText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NothingDue_ProducesNothing()
    {
        var production = await _producer.ProduceAsync(Context());

        Assert.Empty(production.Candidates);
        Assert.Empty(production.CurrentSourceKeys);
        Assert.Empty(_pool.Ranges);
    }

    [Fact]
    public async Task RecentCalls_AreReadForYesterdayAndToday()
    {
        _reminders.Reminders.Add(new ContactReminder(Guid.NewGuid(), "Anna", "a"));

        await _producer.ProduceAsync(Context());

        Assert.Equal(new DataPoolRange(Today.AddDays(-1), Today), Assert.Single(_pool.Ranges));
    }

    [Fact]
    public void SourceKey_NamesTheContactAndTheDay()
    {
        var id = Guid.Parse("8a3c1f2e-0000-4000-8000-000000000001");

        Assert.Equal("contact-reminder:8a3c1f2e000040008000000000000001:2026-12-11", ContactReminderCardProducer.CreateSourceKey(id, Today));
    }

    private static ProactiveContext Context(int minimumSeconds = 60, IReadOnlyList<ProactiveDelivery>? deliveries = null) =>
        new(NowUtc, Today, deliveries ?? [], new AppSettings(MinimumCallSeconds: minimumSeconds));

    private static ContactReminder Reminder(Guid id, string name) => new(id, name, $"Ruf doch {name} an.", $"content://photos/{name}");

    private static ProactiveDelivery Delivery(Guid contactId, DateTime atUtc) => new()
    {
        Id = Guid.NewGuid(),
        CardType = ProactiveCardType.ContactReminder,
        SubjectId = contactId,
        DeliveredAtUtc = atUtc
    };

    private static DataPoolEntry Call(Guid contactId, DateOnly day, int seconds) =>
        DiaryEntries.Create(DataPoolSourceKind.Call, day, "Anruf", 9, direction: CallDirection.Outgoing) with
        {
            RelatedContactId = contactId,
            Duration = seconds > 0 ? TimeSpan.FromSeconds(seconds) : null
        };

    private async Task<Guid> AddContactAsync(string name, string? number)
    {
        var contact = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = Guid.NewGuid().ToString(), DisplayName = name };
        var phones = number is null
            ? new List<ContactPhoneNumber>()
            : [new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = number, MatchKey = PhoneNumberMatcher.GetMatchKey(number)! }];
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, phones)], []);
        return contact.Id;
    }
}
