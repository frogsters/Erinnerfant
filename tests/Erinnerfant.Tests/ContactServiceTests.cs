using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class ContactServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Now);
    private readonly ContactService _service;

    public ContactServiceTests()
    {
        _service = new ContactService(_db.Contacts, new ContactCacheService(_db.Contacts, _time, NullLogger<ContactCacheService>.Instance), _time, NullLogger<ContactService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task SetGroupAndImportance_AreStoredAndKeepEverythingElse()
    {
        var mama = await AddAsync("Mama");
        _time.Now = Now.AddHours(1);

        await _service.SetGroupAsync(mama.Id, ContactGroup.Family);
        await _service.SetImportanceAsync(mama.Id, ContactImportance.Heart);

        var stored = (await _service.GetContactAsync(mama.Id))!;
        Assert.Equal(ContactGroup.Family, stored.Contact.Group);
        Assert.Equal(ContactImportance.Heart, stored.Contact.Importance);
        Assert.Equal("Mama", stored.Contact.DisplayName);
        Assert.Equal(Now.UtcDateTime.AddHours(1), stored.Contact.UpdatedAtUtc);
        Assert.Equal("0664 1234567", Assert.Single(stored.PhoneNumbers).Number);
    }

    [Fact]
    public async Task SetGroup_Null_RemovesTheContactFromItsGroup()
    {
        var mama = await AddAsync("Mama");
        await _service.SetGroupAsync(mama.Id, ContactGroup.Friends);

        await _service.SetGroupAsync(mama.Id, null);

        Assert.Null((await _db.Contacts.GetContactAsync(mama.Id))!.Group);
    }

    [Fact]
    public async Task Changes_OfAnUnknownContact_Throw()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SetGroupAsync(Guid.NewGuid(), ContactGroup.Family));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SetImportanceAsync(Guid.NewGuid(), ContactImportance.Star));
        Assert.Null(await _service.GetContactAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteContact_RemovesItForGoodAndKeepsTheOthers()
    {
        var mama = await AddAsync("Mama", active: false);
        await AddAsync("Papa");

        await _service.DeleteContactAsync(mama.Id);

        Assert.Equal("Papa", Assert.Single(await _service.GetContactsAsync()).DisplayName);
        Assert.Empty(await _db.Contacts.GetPhoneNumbersAsync(mama.Id));
    }

    private async Task<SocialContact> AddAsync(string name, bool active = true)
    {
        var contact = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = name, DisplayName = name, IsActive = active, CreatedAtUtc = Now.UtcDateTime, UpdatedAtUtc = Now.UtcDateTime };
        var phone = new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = "0664 1234567", MatchKey = "1234567" };
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, [phone])], []);
        return contact;
    }
}
