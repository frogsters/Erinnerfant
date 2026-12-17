using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>What the contacts page lists (issue #119): Erinnerfant contacts by group and the other address book entries once each.</summary>
public sealed class Issue119ContactBookBuilderTests
{
    [Fact]
    public void Groups_HoldTheActiveErinnerfantContacts_InGroupOrder_SortedByName()
    {
        var zoe = Stored("Zoe", ContactGroup.Family, ["0664 1"]);
        var anna = Stored("Anna", ContactGroup.Family, ["0664 2"]);
        var bert = Stored("Bert", ContactGroup.Acquaintances, ["0664 3"]);
        var gone = Stored("Gone", ContactGroup.Friends, ["0664 4"], isActive: false);
        var loose = Stored("Ohne Gruppe", null, ["0664 5"]);

        var book = Build([zoe, anna, bert, gone, loose], [], includeOthers: false);

        Assert.Equal([ContactGroup.Family, ContactGroup.Acquaintances], book.Groups.Select(g => g.Group));
        Assert.Equal(["Anna", "Zoe"], book.Groups[0].Entries.Select(e => e.DisplayName));
        Assert.All(book.Groups.SelectMany(g => g.Entries), e => Assert.True(e.IsAppContact));
        Assert.Empty(book.Others);
    }

    [Fact]
    public void Others_AreOnlyListedWhenSwitchedOn()
    {
        var entries = new[] { Device("x", "Xaver", "0699 1111111") };

        Assert.Empty(Build([], entries, includeOthers: false).Others);
        Assert.Equal(["Xaver"], Build([], entries, includeOthers: true).Others.Select(e => e.DisplayName));
    }

    [Fact]
    public void Others_LeaveOutErinnerfantContacts_ByIdAndByNumber()
    {
        var anna = Stored("Anna", ContactGroup.Family, ["+43 664 1234567"], deviceId: "anna");
        var loose = Stored("Ohne Gruppe", null, ["0699 7654321"], deviceId: "loose");
        var entries = new[]
        {
            Device("anna", "Anna", "+43 664 1234567"),
            Device("anna-copy", "Anna (Google)", "0664 1234567"),
            Device("loose", "Ohne Gruppe", "0699 7654321")
        };

        var others = Build([anna, loose], entries, includeOthers: true).Others;

        Assert.Equal(["loose"], others.Select(e => e.DeviceContactId));
        Assert.False(others[0].IsAppContact);
    }

    [Fact]
    public void Others_ListRepeatedEntriesOnce()
    {
        var entries = new[]
        {
            Device("1", "Bernd", "0699 1112223"),
            Device("2", "Bernd", "+43 699 1112223"),
            Device("3", "+43 650 6740292", "+43 650 6740292"),
            Device("4", "+43 650 6740292", "+43 650 6740292"),
            Device("5", "0699 1112223", "0699 1112223")
        };

        var others = Build([], entries, includeOthers: true).Others;

        Assert.Equal(["1", "3"], others.Select(e => e.DeviceContactId).Order());
    }

    [Theory]
    [InlineData("+43 650 6740292", "+43 650 6740292", false)]
    [InlineData("06506740292", "+43 650 6740292", false)]
    [InlineData("", "0650 1", false)]
    [InlineData("Anna", "0650 1", true)]
    public void AnEntryWithoutName_IsRecognized(string name, string number, bool hasName)
    {
        Assert.Equal(hasName, new ContactBookEntry("id", null, name, [number], null).HasName);
    }

    [Fact]
    public void RepeatedNumbersOfOneContact_AreListedOnce()
    {
        var anna = Stored("Anna", ContactGroup.Family, ["0664 1234567", "+43 664 1234567"]);

        var entry = Build([anna], [], includeOthers: false).Groups[0].Entries[0];

        Assert.Single(entry.PhoneNumbers);
    }

    private static (SocialContact Contact, string[] Numbers) Stored(
        string name,
        ContactGroup? group,
        string[] numbers,
        bool isActive = true,
        string? deviceId = null) =>
        (new SocialContact { Id = Guid.NewGuid(), DeviceContactId = deviceId ?? name, DisplayName = name, Group = group, IsActive = isActive }, numbers);

    private static PhonebookEntry Device(string id, string name, params string[] numbers) => new(id, name, numbers);

    private static ContactBookContents Build(
        IReadOnlyList<(SocialContact Contact, string[] Numbers)> stored,
        IReadOnlyList<PhonebookEntry> addressBook,
        bool includeOthers) =>
        ContactBookBuilder.Build(
            stored.Select(s => s.Contact).ToList(),
            stored.SelectMany(s => s.Numbers.Select(n => ContactPhoneNumbers.Create(s.Contact.Id, n))).ToList(),
            addressBook,
            includeOthers);
}

/// <summary>Adding, changing and deleting on the contacts page (issue #119): Erinnerfant and the address book together.</summary>
public sealed class Issue119ContactBookServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 18, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FakeDeviceContactReader _reader = new();
    private readonly FakeDeviceContactWriter _writer = new();
    private readonly FakeContactPermissionService _permissions;
    private readonly FakeDashboardWidgetSettingsService _widgets = new();
    private readonly ContactService _contacts;
    private readonly ContactFavoritesService _favorites;
    private readonly ContactBookService _book;

    public Issue119ContactBookServiceTests()
    {
        var time = new FixedTimeProvider(Now);
        _permissions = new FakeContactPermissionService(_reader, _writer);
        _contacts = new ContactService(_db.Contacts, new ContactCacheService(_db.Contacts, time, NullLogger<ContactCacheService>.Instance), time, NullLogger<ContactService>.Instance);
        _favorites = new ContactFavoritesService(_widgets, _contacts, NullLogger<ContactFavoritesService>.Instance);
        var phonebook = new PhonebookService(_reader, _writer, _permissions, NullLogger<PhonebookService>.Instance);
        _book = new ContactBookService(phonebook, _contacts, _favorites, _db.EmergencySettings, NullLogger<ContactBookService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task ANewContactWithoutGroup_IsRefused_AndNothingIsWritten()
    {
        var result = await _book.SaveAsync(null, Draft("Clara", null, "0676 111222"));

        Assert.Equal(ContactBookChangeStatus.GroupMissing, result.Status);
        Assert.Empty(_writer.Created);
        Assert.Empty(await _contacts.GetContactsAsync());
    }

    [Fact]
    public async Task ANewContact_IsWrittenToTheAddressBook_AndStoredInItsGroup()
    {
        var changed = 0;
        _book.Changed += (_, _) => changed++;

        var result = await _book.SaveAsync(null, Draft("  Clara   Huber ", ContactGroup.Friends, "0676 111222"));

        Assert.True(result.Succeeded);
        Assert.Equal("new-1", result.DeviceContactId);
        Assert.Equal("Clara Huber", _writer.Created[0].Name);
        Assert.Equal(["0676 111222"], _writer.Created[0].Numbers);
        var stored = await _contacts.GetContactByDeviceIdAsync("new-1");
        Assert.NotNull(stored);
        Assert.Equal(ContactGroup.Friends, stored.Contact.Group);
        Assert.Equal("Clara Huber", stored.Contact.DisplayName);
        Assert.Equal(["0676 111222"], stored.PhoneNumbers.Select(n => n.Number));
        Assert.False(_favorites.IsFavorite(stored.Contact.Id));
        Assert.Equal(1, changed);
    }

    [Fact]
    public async Task ANewContact_AppearsInItsGroup_AndNotAgainAmongTheOthers()
    {
        await _book.SaveAsync(null, Draft("Clara", ContactGroup.Family, "0676 111222"));
        _reader.Contacts.Add(new DeviceContact("new-1", "Clara", ["0676 111222"]));
        _reader.Contacts.Add(new DeviceContact("other", "Otto", ["0699 5"]));

        var book = await _book.GetAsync(includeOthers: true, refresh: true);

        Assert.Equal(["Clara"], book.Groups.Single(g => g.Group == ContactGroup.Family).Entries.Select(e => e.DisplayName));
        Assert.Equal(["Otto"], book.Others.Select(e => e.DisplayName));
    }

    [Fact]
    public async Task WithoutWritePermission_NothingIsStoredAnywhere()
    {
        _writer.HasWriteAccess = false;
        _permissions.GrantWrite = false;

        var result = await _book.SaveAsync(null, Draft("Clara", ContactGroup.Family, "0676 111222"));

        Assert.Equal(ContactBookChangeStatus.PermissionDenied, result.Status);
        Assert.Empty(_writer.Created);
        Assert.Empty(await _contacts.GetContactsAsync());
    }

    [Fact]
    public async Task AnIncompleteContact_IsInvalid()
    {
        var result = await _book.SaveAsync(null, Draft("", ContactGroup.Family, "0676 111222"));

        Assert.Equal(ContactBookChangeStatus.Invalid, result.Status);
        Assert.Equal(PhonebookDraftError.NameMissing, result.Error);
    }

    [Fact]
    public async Task AnErinnerfantContact_KeepsAGroup_AndTakesOverNameAndNumbers()
    {
        await _book.SaveAsync(null, Draft("Clara", ContactGroup.Family, "0676 111222"));

        Assert.Equal(ContactBookChangeStatus.GroupMissing, (await _book.SaveAsync("new-1", Draft("Clara", null, "0676 111222"))).Status);

        var result = await _book.SaveAsync("new-1", new ContactBookDraft("Clara B.", [new PhonebookNumberDraft(1000, "0676 999")], ContactGroup.Acquaintances));

        Assert.True(result.Succeeded);
        var stored = await _contacts.GetContactByDeviceIdAsync("new-1");
        Assert.Equal(("Clara B.", ContactGroup.Acquaintances), (stored!.Contact.DisplayName, stored.Contact.Group));
        Assert.Equal(["0676 999"], stored.PhoneNumbers.Select(n => n.Number));
        Assert.Single(_writer.Applied);
    }

    [Fact]
    public async Task AnotherContactWithoutGroup_IsOnlyChangedInTheAddressBook()
    {
        _writer.Stored["otto"] = new PhonebookContactDetails("otto", "Otto", [new PhonebookNumber(1, "0699 5")]);

        var result = await _book.SaveAsync("otto", new ContactBookDraft("Otto K.", [new PhonebookNumberDraft(1, "0699 5")], null));

        Assert.True(result.Succeeded);
        Assert.Single(_writer.Applied);
        Assert.Empty(await _contacts.GetContactsAsync());
    }

    [Fact]
    public async Task AnotherContactGivenAGroup_BecomesAnErinnerfantContact()
    {
        _writer.Stored["otto"] = new PhonebookContactDetails("otto", "Otto", [new PhonebookNumber(1, "0699 5")]);

        await _book.SaveAsync("otto", new ContactBookDraft("Otto", [new PhonebookNumberDraft(1, "0699 5")], ContactGroup.Friends));

        Assert.Equal(ContactGroup.Friends, (await _contacts.GetContactByDeviceIdAsync("otto"))!.Contact.Group);
        Assert.Equal(ContactGroup.Friends, (await _book.GetDetailsAsync("otto"))!.Group);
    }

    [Fact]
    public async Task Delete_RemovesTheContactFromBothPlaces_AndFromTheFavorites()
    {
        await _book.SaveAsync(null, Draft("Clara", ContactGroup.Family, "0676 111222"));
        var id = (await _contacts.GetContactByDeviceIdAsync("new-1"))!.Contact.Id;
        _favorites.SetFavorite(id, true);

        var status = await _book.DeleteAsync("new-1");

        Assert.Equal(ContactBookChangeStatus.Done, status);
        Assert.Equal(["new-1"], _writer.Deleted);
        Assert.Null(await _contacts.GetContactByDeviceIdAsync("new-1"));
        Assert.False(_favorites.IsFavorite(id));
    }

    [Fact]
    public async Task TheEmergencyContact_IsNotDeleted()
    {
        await _book.SaveAsync(null, Draft("Tochter Anna", ContactGroup.Family, "0664 1234567"));
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyContactName = "Anna", EmergencyPhoneNumber = "+436641234567" });

        var status = await _book.DeleteAsync("new-1");

        Assert.Equal(ContactBookChangeStatus.Protected, status);
        Assert.Empty(_writer.Deleted);
        Assert.NotNull(await _contacts.GetContactByDeviceIdAsync("new-1"));
    }

    [Fact]
    public async Task WithoutReadAccess_OnlyTheErinnerfantContactsAreShown()
    {
        await _book.SaveAsync(null, Draft("Clara", ContactGroup.Family, "0676 111222"));
        _reader.Contacts.Add(new DeviceContact("other", "Otto", ["0699 5"]));
        _reader.HasAccess = false;

        var book = await _book.GetAsync(includeOthers: true, refresh: true);

        Assert.Single(book.Groups);
        Assert.Empty(book.Others);
    }

    private static ContactBookDraft Draft(string name, ContactGroup? group, string number) =>
        new(name, [new PhonebookNumberDraft(null, number)], group);
}
