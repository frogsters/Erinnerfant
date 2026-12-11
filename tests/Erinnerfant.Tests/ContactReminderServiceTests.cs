using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class ContactReminderServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Now);
    private readonly FakeCallLogReader _callLog = new();
    private readonly FeatureFlagService _features;
    private readonly ContactReminderService _service;

    public ContactReminderServiceTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        var tracker = new ContactCallTracker(_db.Contacts, _db.Calls, _callLog, new FakeSettingsService(), _time, NullLogger<ContactCallTracker>.Instance);
        _service = new ContactReminderService(_db.Contacts, tracker, _features, _time, NullLogger<ContactReminderService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task GetDueReminders_ReturnsTheMostOverdueActiveGroupedContacts()
    {
        await AddAsync("Mama", ContactImportance.Heart, daysSinceLastCall: 22);
        await AddAsync("Anna", ContactImportance.Star, daysSinceLastCall: 20);
        await AddAsync("Papa", ContactImportance.Heart, daysSinceLastCall: 2);
        await AddAsync("Oma", ContactImportance.Heart, daysSinceLastCall: 60, active: false);
        await AddAsync("Nachbar", ContactImportance.Heart, daysSinceLastCall: 60, group: null);

        var reminders = await _service.GetDueRemindersAsync(maxCount: 5);

        Assert.Equal(new[] { "Mama", "Anna" }, reminders.Select(r => r.DisplayName));
        Assert.Equal("Du hast Mama seit drei Wochen nicht angerufen. Ruf doch mal wieder an.", reminders[0].Text);
        Assert.Equal(22.0 / 7, reminders[0].OverdueRatio, precision: 6);
        Assert.Single(await _service.GetDueRemindersAsync(maxCount: 1));
    }

    [Fact]
    public async Task GetDueReminders_TakesRecentCallsFromTheCallLogIntoAccount()
    {
        await AddAsync("Mama", ContactImportance.Heart, daysSinceLastCall: 22, number: "0664 1234567");
        _callLog.Entries.Add(new CallLogEntry { ExternalCallId = "1", PhoneNumber = "+43 664 1234567", DurationSeconds = 90, Direction = CallDirection.Incoming, TimestampUtc = Now.UtcDateTime.AddDays(-1) });

        Assert.Empty(await _service.GetDueRemindersAsync(maxCount: 3));
    }

    [Fact]
    public async Task GetDueReminders_RefreshesTheCallLogAtMostHourly()
    {
        await _service.GetDueRemindersAsync(maxCount: 1);
        _callLog.Entries.Add(new CallLogEntry { ExternalCallId = "1", PhoneNumber = "0664 1234567", DurationSeconds = 90, Direction = CallDirection.Incoming, TimestampUtc = Now.UtcDateTime });
        await AddAsync("Mama", ContactImportance.Heart, daysSinceLastCall: 22, number: "0664 1234567");

        Assert.Single(await _service.GetDueRemindersAsync(maxCount: 1));

        _time.Now = Now + ContactReminderService.RefreshInterval;
        Assert.Empty(await _service.GetDueRemindersAsync(maxCount: 1));
    }

    [Fact]
    public async Task GetDueReminders_FeatureDisabled_IsEmpty()
    {
        await AddAsync("Mama", ContactImportance.Heart, daysSinceLastCall: 22);
        await _features.SetFeatureEnabledAsync(FeatureNames.Contacts, false);

        Assert.Empty(await _service.GetDueRemindersAsync(maxCount: 3));
        Assert.Null(_callLog.LastMaxCount);
    }

    [Fact]
    public async Task GetDueReminders_StorageFailure_IsEmptyInsteadOfThrowing()
    {
        await AddAsync("Mama", ContactImportance.Heart, daysSinceLastCall: 22);
        await _db.DisposeAsync();

        Assert.Empty(await _service.GetDueRemindersAsync(maxCount: 3));
    }

    private async Task AddAsync(
        string name,
        ContactImportance importance,
        int daysSinceLastCall,
        bool active = true,
        ContactGroup? group = ContactGroup.Family,
        string number = "0699 0000000")
    {
        var contact = new SocialContact
        {
            Id = Guid.NewGuid(),
            DeviceContactId = name,
            DisplayName = name,
            Group = group,
            Importance = importance,
            IsActive = active,
            LastCalledAtUtc = Now.UtcDateTime.AddDays(-daysSinceLastCall),
            CreatedAtUtc = Now.UtcDateTime.AddDays(-365),
            UpdatedAtUtc = Now.UtcDateTime.AddDays(-365)
        };
        var phone = new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = number, MatchKey = PhoneNumberMatcher.GetMatchKey(number)! };
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, [phone])], []);
    }
}
