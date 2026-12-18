using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Contact photos on the contacts page and dialpad suggestions (issue #121).</summary>
public sealed class Issue121ContactBookPhotoTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 22, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FakeDeviceContactReader _reader = new();
    private readonly FakeDeviceContactWriter _writer = new();
    private readonly FakeContactPermissionService _permissions;
    private readonly FakeDashboardWidgetSettingsService _widgets = new();
    private readonly ContactService _contacts;
    private readonly ContactFavoritesService _favorites;
    private readonly PhonebookService _phonebook;
    private readonly ContactBookService _book;

    public Issue121ContactBookPhotoTests()
    {
        var time = new FixedTimeProvider(Now);
        _permissions = new FakeContactPermissionService(_reader, _writer);
        _contacts = new ContactService(_db.Contacts, new ContactCacheService(_db.Contacts, time, NullLogger<ContactCacheService>.Instance), time, NullLogger<ContactService>.Instance);
        _favorites = new ContactFavoritesService(_widgets, _contacts, NullLogger<ContactFavoritesService>.Instance);
        _phonebook = new PhonebookService(_reader, _writer, _permissions, NullLogger<PhonebookService>.Instance);
        _book = new ContactBookService(_phonebook, _contacts, _favorites, _db.EmergencySettings, NullLogger<ContactBookService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public void Builder_UsesStoredPhoto_AndFallsBackToAddressBookPhotoByDeviceId()
    {
        var withStored = new SocialContact
        {
            Id = Guid.NewGuid(),
            DeviceContactId = "anna",
            DisplayName = "Anna",
            Group = ContactGroup.Family,
            IsActive = true,
            PhotoUri = "/local/anna.jpg"
        };
        var withoutStored = new SocialContact
        {
            Id = Guid.NewGuid(),
            DeviceContactId = "bruno",
            DisplayName = "Bruno",
            Group = ContactGroup.Friends,
            IsActive = true,
            PhotoUri = null
        };
        var noPhoto = new SocialContact
        {
            Id = Guid.NewGuid(),
            DeviceContactId = "clara",
            DisplayName = "Clara",
            Group = ContactGroup.Acquaintances,
            IsActive = true,
            PhotoUri = "   "
        };
        var numbers = new[]
        {
            ContactPhoneNumbers.Create(withStored.Id, "0664 100"),
            ContactPhoneNumbers.Create(withoutStored.Id, "0664 200"),
            ContactPhoneNumbers.Create(noPhoto.Id, "0664 300")
        };
        var addressBook = new[]
        {
            new PhonebookEntry("anna", "Anna", ["0664 100"], "content://contacts/anna"),
            new PhonebookEntry("bruno", "Bruno", ["0664 200"], "content://contacts/bruno"),
            new PhonebookEntry("otto", "Otto", ["0699 400"], "content://contacts/otto"),
            new PhonebookEntry("fritz", "Fritz", ["0699 500"], null)
        };

        var book = ContactBookBuilder.Build([withStored, withoutStored, noPhoto], numbers, addressBook, includeOthers: true);

        Assert.Equal("/local/anna.jpg", book.Groups.Single(g => g.Group == ContactGroup.Family).Entries[0].PhotoUri);
        Assert.Equal("content://contacts/bruno", book.Groups.Single(g => g.Group == ContactGroup.Friends).Entries[0].PhotoUri);
        Assert.Null(book.Groups.Single(g => g.Group == ContactGroup.Acquaintances).Entries[0].PhotoUri);
        Assert.Equal("content://contacts/otto", book.Others.Single(o => o.DeviceContactId == "otto").PhotoUri);
        Assert.Null(book.Others.Single(o => o.DeviceContactId == "fritz").PhotoUri);
    }

    [Fact]
    public async Task Service_ResolvesMissingErinnerfantContactPhoto_FromAddressBookEvenWhenOthersAreHidden()
    {
        _reader.Contacts.Add(new DeviceContact("otto", "Otto", ["0699 123456"], PhotoUri: "content://contacts/otto"));
        _reader.Contacts.Add(new DeviceContact("fritz", "Fritz", ["0699 654321"], PhotoUri: "content://contacts/fritz"));
        await _contacts.SaveFromAddressBookAsync("otto", "Otto", ["0699 123456"], ContactGroup.Friends);

        var book = await _book.GetAsync(includeOthers: false, refresh: true);

        Assert.Empty(book.Others);
        var otto = Assert.Single(Assert.Single(book.Groups).Entries);
        Assert.Equal("content://contacts/otto", otto.PhotoUri);
    }

    [Theory]
    [InlineData("content://contacts/1", true)]
    [InlineData("/storage/emulated/0/photo.jpg", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void ContactBookItemViewModel_ExposesPhotoUriAndHasPhoto(string? photoUri, bool expectedHasPhoto)
    {
        var entry = new ContactBookEntry("id-1", Guid.NewGuid(), "Anna", ["0664 123"], ContactGroup.Family, photoUri);
        var item = new ContactBookItemViewModel(entry, "Anna", "0664 123", false, _ => Task.CompletedTask, _ => Task.CompletedTask);

        Assert.Equal(photoUri, item.PhotoUri);
        Assert.Equal(expectedHasPhoto, item.HasPhoto);
    }

    [Fact]
    public async Task DialpadSuggestions_ForwardPhotoUriFromPhonebook()
    {
        _reader.Contacts.Add(new DeviceContact("anna", "Anna", ["0664 1234567"], PhotoUri: "content://contacts/anna"));
        _reader.Contacts.Add(new DeviceContact("bert", "Bert", ["0664 1239999"], PhotoUri: null));
        var dialpad = new DialpadViewModel(
            new FakePhoneCallLauncher(),
            _phonebook,
            new PlainPhoneNumberFormatter(),
            NullLogger<DialpadViewModel>.Instance);

        await dialpad.LoadAsync();
        dialpad.SetNumber("0664");

        var anna = Assert.Single(dialpad.Suggestions, s => s.Name == "Anna");
        var bert = Assert.Single(dialpad.Suggestions, s => s.Name == "Bert");
        Assert.Equal("content://contacts/anna", anna.PhotoUri);
        Assert.True(anna.HasPhoto);
        Assert.Null(bert.PhotoUri);
        Assert.False(bert.HasPhoto);
    }

    [Fact]
    public void ContactBookPageAndPhonePage_BindContactPhotosWithPersonIconFallback()
    {
        var contactBookPage = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Markup", "Views", "ContactBookPage.xaml"));
        var contactBookBindings = contactBookPage.Descendants().SelectMany(e => e.Attributes()).Select(a => a.Value).ToList();
        Assert.Contains("{StaticResource ContactListAvatarBorder}", contactBookBindings);
        Assert.Contains("{Binding Item.PhotoUri, Converter={StaticResource AvatarImageSource}}", contactBookBindings);
        Assert.Contains("{Binding Item.HasPhoto}", contactBookBindings);
        Assert.Contains("{x:Static res:Icons.Person}", contactBookBindings);

        var phonePage = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Markup", "Views", "PhonePage.xaml"));
        var phoneBindings = phonePage.Descendants().SelectMany(e => e.Attributes()).Select(a => a.Value).ToList();
        Assert.Contains("{StaticResource ContactListAvatarBorder}", phoneBindings);
        Assert.Contains("{Binding PhotoUri, Converter={StaticResource AvatarImageSource}}", phoneBindings);
        Assert.Contains("{Binding HasPhoto}", phoneBindings);
        Assert.Contains("{x:Static res:Icons.Person}", phoneBindings);

        var styles = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Markup", "Styles", "Styles.xaml"));
        Assert.Contains("x:Key=\"ContactListAvatarBorder\"", styles);

        var androidReader = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Markup", "Startup", "AndroidDeviceContactReader.cs"));
        Assert.Contains("photo_thumb_uri", androidReader);
    }
}
