using Erinnerfant.Models;

namespace Erinnerfant.Tests;

public sealed class ContactRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Day = new(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task SaveAndGet_RoundTripsAllFields()
    {
        var contact = Contact("Mama");
        contact.Email = "mama@example.at";
        contact.PhotoUri = "content://com.android.contacts/contacts/1/photo";
        contact.Group = ContactGroup.Family;
        contact.Importance = ContactImportance.Heart;
        contact.IsActive = false;
        contact.LastCalledAtUtc = Day.AddDays(-3);

        await _db.Contacts.SaveContactAsync(contact);
        var loaded = await _db.Contacts.GetContactAsync(contact.Id);

        Assert.NotNull(loaded);
        Assert.Equal("lookup-Mama", loaded.DeviceContactId);
        Assert.Equal("Mama", loaded.DisplayName);
        Assert.Equal("mama@example.at", loaded.Email);
        Assert.Equal("content://com.android.contacts/contacts/1/photo", loaded.PhotoUri);
        Assert.Equal(ContactGroup.Family, loaded.Group);
        Assert.Equal(ContactImportance.Heart, loaded.Importance);
        Assert.False(loaded.IsActive);
        Assert.Equal(Day.AddDays(-3).Ticks, loaded.LastCalledAtUtc?.Ticks);
        Assert.Equal(Day.Ticks, loaded.CreatedAtUtc.Ticks);
    }

    [Fact]
    public async Task NewContact_DefaultsToActiveUnmarkedAndWithoutGroup()
    {
        var contact = new SocialContact();

        Assert.True(contact.IsActive);
        Assert.Null(contact.Group);
        Assert.Equal(ContactImportance.Unmarked, contact.Importance);
        Assert.Null(await _db.Contacts.GetContactAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetContacts_ReturnsActiveAndInactiveOrderedByName()
    {
        var inactive = Contact("Bernd");
        inactive.IsActive = false;
        await _db.Contacts.SaveContactAsync(Contact("clara"));
        await _db.Contacts.SaveContactAsync(inactive);
        await _db.Contacts.SaveContactAsync(Contact("Anna"));

        var contacts = await _db.Contacts.GetContactsAsync();

        Assert.Equal(new[] { "Anna", "Bernd", "clara" }, contacts.Select(c => c.DisplayName));
    }

    [Fact]
    public async Task DeviceContactId_IsUnique()
    {
        await _db.Contacts.SaveContactAsync(Contact("Mama"));
        var duplicate = Contact("Mama");

        await _db.Contacts.SaveContactAsync(duplicate);

        Assert.Equal(duplicate.Id, Assert.Single(await _db.Contacts.GetContactsAsync()).Id);
    }

    [Fact]
    public async Task ApplySync_ReplacesThePhoneNumbersOfUpsertsAndKeepsThoseOfOthers()
    {
        var mama = Contact("Mama");
        var papa = Contact("Papa");
        await _db.Contacts.ApplySyncAsync(
            [new SocialContactDetails(mama, [Number(mama, "0664 1111111", "1111111"), Number(mama, "01 2222222", "2222222")]),
             new SocialContactDetails(papa, [Number(papa, "0676 3333333", "3333333")])],
            []);

        papa.IsActive = false;
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(mama, [Number(mama, "0699 4444444", "4444444")])], [papa]);

        var mamaNumbers = await _db.Contacts.GetPhoneNumbersAsync(mama.Id);
        Assert.Equal("0699 4444444", Assert.Single(mamaNumbers).Number);
        Assert.Equal("0676 3333333", Assert.Single(await _db.Contacts.GetPhoneNumbersAsync(papa.Id)).Number);
        Assert.False((await _db.Contacts.GetContactAsync(papa.Id))!.IsActive);
        Assert.Equal(2, (await _db.Contacts.GetAllPhoneNumbersAsync()).Count);
    }

    [Fact]
    public async Task FindPhoneNumbers_ReturnsOnlyMatchingKeys()
    {
        var mama = Contact("Mama");
        await _db.Contacts.ApplySyncAsync(
            [new SocialContactDetails(mama, [Number(mama, "0664 1111111", "1111111"), Number(mama, "01 2222222", "2222222")])],
            []);

        var found = await _db.Contacts.FindPhoneNumbersAsync(["2222222", "9999999", "2222222"]);

        Assert.Equal("01 2222222", Assert.Single(found).Number);
        Assert.Empty(await _db.Contacts.FindPhoneNumbersAsync([]));
    }

    [Fact]
    public async Task UpdateLastCalled_OnlyMovesForward()
    {
        var mama = Contact("Mama");
        await _db.Contacts.SaveContactAsync(mama);

        Assert.True(await _db.Contacts.UpdateLastCalledAsync(mama.Id, Day));
        Assert.False(await _db.Contacts.UpdateLastCalledAsync(mama.Id, Day.AddDays(-1)));
        Assert.False(await _db.Contacts.UpdateLastCalledAsync(mama.Id, Day));
        Assert.True(await _db.Contacts.UpdateLastCalledAsync(mama.Id, Day.AddHours(2)));
        Assert.False(await _db.Contacts.UpdateLastCalledAsync(Guid.NewGuid(), Day));

        Assert.Equal(Day.AddHours(2).Ticks, (await _db.Contacts.GetContactAsync(mama.Id))!.LastCalledAtUtc?.Ticks);
    }

    [Fact]
    public async Task DeleteContact_RemovesTheContactAndItsPhoneNumbers()
    {
        var mama = Contact("Mama");
        var papa = Contact("Papa");
        await _db.Contacts.ApplySyncAsync(
            [new SocialContactDetails(mama, [Number(mama, "0664 1111111", "1111111")]),
             new SocialContactDetails(papa, [Number(papa, "0676 3333333", "3333333")])],
            []);

        await _db.Contacts.DeleteContactAsync(mama.Id);

        Assert.Null(await _db.Contacts.GetContactAsync(mama.Id));
        Assert.Empty(await _db.Contacts.GetPhoneNumbersAsync(mama.Id));
        Assert.Single(await _db.Contacts.GetContactsAsync());
        Assert.Single(await _db.Contacts.GetAllPhoneNumbersAsync());
    }

    private static SocialContact Contact(string name) => new()
    {
        Id = Guid.NewGuid(),
        DeviceContactId = $"lookup-{name}",
        DisplayName = name,
        CreatedAtUtc = Day,
        UpdatedAtUtc = Day
    };

    private static ContactPhoneNumber Number(SocialContact contact, string number, string key) =>
        new() { Id = Guid.NewGuid(), ContactId = contact.Id, Number = number, MatchKey = key };
}
