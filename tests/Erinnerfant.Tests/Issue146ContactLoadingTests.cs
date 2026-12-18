using System.Diagnostics;
using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Faster loading of the phone contacts (issue #146), step 1: indexed number matching and the stored contacts alone.</summary>
public sealed class Issue146ContactLoadingTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private static readonly string[] Samples =
    [
        "+43 664 1234567", "0664 1234567", "0043 664 1234567", "0664/1234567", "1234567", "1234", "0650 999",
        "01 5550123", "+43 1 5550123", "0699 7654321", "0699 7654322", "", "  ", "112", "0800 123 456", "0049 30 1234567"
    ];

    [Fact]
    public void TheIndex_FindsTheSameLines_AsComparingWithEveryNumber()
    {
        var random = new Random(146);
        for (var round = 0; round < 200; round++)
        {
            var stored = Enumerable.Range(0, random.Next(0, 12)).Select(_ => Samples[random.Next(Samples.Length)]).ToList();
            foreach (var includeExact in new[] { false, true })
            {
                var index = new PhoneNumberIndex(includeExact);
                index.AddRange(stored);
                foreach (var query in Samples)
                {
                    var expected = includeExact
                        ? stored.Any(s => string.Equals(s.Trim(), query.Trim(), StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(query)
                            || PhoneNumberMatcher.AreSame(s, query))
                        : stored.Any(s => PhoneNumberMatcher.AreSame(s, query));
                    Assert.Equal(expected, index.Contains(query));
                }
            }
        }
    }

    [Fact]
    public void BuildingTheContactsPage_WithMoreThan400Contacts_StaysFast_AndKeepsTheResult()
    {
        var (stored, numbers, addressBook) = CreateAddressBook(appContacts: 40, others: 600);

        var watch = Stopwatch.StartNew();
        var book = ContactBookBuilder.Build(stored, numbers, addressBook, includeOthers: true);
        watch.Stop();

        Assert.Equal(40, book.Groups.Sum(g => g.Entries.Count));
        Assert.Equal(ExpectedOthers(600, 40), book.Others.Count);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"Building took {watch.ElapsedMilliseconds} ms.");
    }

    /// <summary>Counts the other contacts with the rules of issue #119, comparing every number with every other.</summary>
    private static int ExpectedOthers(int others, int appContacts)
    {
        var appNumbers = Enumerable.Range(0, appContacts).Select(i => $"0664 {1000000 + i}").ToList();
        var candidates = new List<(string Name, string Number)>();
        for (var i = 0; i < others; i++)
        {
            var number = i % 5 == 0 ? $"+43 664 {1000000 + i % appContacts}" : $"0699 {2000000 + i}";
            var name = $"Other {i:D3}";
            if (i % 10 == 3)
            {
                name = $"Other {i - 1:D3}";
                number = $"0699 {2000000 + i - 1}";
            }

            if (!appNumbers.Any(a => PhoneNumberMatcher.AreSame(a, number)))
            {
                candidates.Add((name, number));
            }
        }

        return candidates.DistinctBy(c => c.Name.ToUpperInvariant() + "|" + PhoneNumberMatcher.GetMatchKey(c.Number)).Count();
    }

    [Fact]
    public async Task TheStoredContacts_AreReturnedWithoutReadingTheAddressBook()
    {
        var reader = new FakeDeviceContactReader();
        reader.Contacts.Add(new DeviceContact("otto", "Otto", ["0699 1234567"]));
        var phonebook = new PhonebookService(reader, new FakeDeviceContactWriter(), new FakeContactPermissionService(reader, new FakeDeviceContactWriter()), NullLogger<PhonebookService>.Instance);
        var contacts = new ContactService(_db.Contacts, new ContactCacheService(_db.Contacts, TimeProvider.System, NullLogger<ContactCacheService>.Instance), TimeProvider.System, NullLogger<ContactService>.Instance);
        var book = new ContactBookService(phonebook, contacts, new ContactFavoritesService(new FakeDashboardWidgetSettingsService(), contacts, NullLogger<ContactFavoritesService>.Instance), _db.EmergencySettings, NullLogger<ContactBookService>.Instance);
        var anna = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = "anna", DisplayName = "Anna", Group = ContactGroup.Family };
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(anna, [ContactPhoneNumbers.Create(anna.Id, "0664 1234567")])], []);

        var stored = await book.GetStoredAsync();

        Assert.Equal("Anna", Assert.Single(Assert.Single(stored.Groups).Entries).DisplayName);
        Assert.Empty(stored.Others);
        Assert.Equal(0, reader.ReadCount);
    }

    internal static (List<SocialContact> Stored, List<ContactPhoneNumber> Numbers, List<PhonebookEntry> AddressBook) CreateAddressBook(
        int appContacts,
        int others)
    {
        var stored = new List<SocialContact>();
        var numbers = new List<ContactPhoneNumber>();
        var addressBook = new List<PhonebookEntry>();
        for (var i = 0; i < appContacts; i++)
        {
            var number = $"0664 {1000000 + i}";
            var contact = new SocialContact
            {
                Id = Guid.NewGuid(),
                DeviceContactId = $"app-{i}",
                DisplayName = $"App {i:D3}",
                Group = (ContactGroup)(i % 3)
            };
            stored.Add(contact);
            numbers.Add(ContactPhoneNumbers.Create(contact.Id, number));
            addressBook.Add(new PhonebookEntry(contact.DeviceContactId, contact.DisplayName, [number]));
        }

        for (var i = 0; i < others; i++)
        {
            var number = i % 5 == 0 ? $"+43 664 {1000000 + i % appContacts}" : $"0699 {2000000 + i}";
            var name = i % 10 == 3 ? $"Other {i - 1:D3}" : $"Other {i:D3}";
            if (i % 10 == 3)
            {
                number = $"0699 {2000000 + i - 1}";
            }

            addressBook.Add(new PhonebookEntry($"other-{i}", name, [number]));
        }

        return (stored, numbers, addressBook);
    }
}
