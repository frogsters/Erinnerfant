using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Tests;

public sealed class ContactPickerSearchTests
{
    private sealed record Entry(string Name, string Group, params string[] Numbers) : IContactSearchable
    {
        public string SearchText { get; } = ContactPickerSearch.BuildSearchText(Name, Group, Numbers);

        public string PhoneDigits { get; } = ContactPickerSearch.BuildPhoneDigits(Numbers);
    }

    private static readonly Entry[] Small =
    [
        new("Anna Huber", "Familie", "+43 664 1234567"),
        new("Bernd Müller", "Freunde", "0660 7654321"),
        new("Dr. Weber", "Ärzte", "01 5123456"),
        new("Maria Huber", "Familie", "0043 664 7777777", "0699 1111111")
    ];

    /// <summary>An address book of 600 contacts, as on the device of the senior.</summary>
    private static Entry[] LargeAddressBook() => Enumerable.Range(1, 600)
        .Select(i => new Entry($"Kontakt {i:D3}", i % 3 == 0 ? "Familie" : "Bekannte", $"0664 {i:D7}"))
        .ToArray();

    [Theory]
    [InlineData("anna", new[] { "Anna Huber" })]
    [InlineData("HUBER", new[] { "Anna Huber", "Maria Huber" })]
    [InlineData("muller", new[] { "Bernd Müller" })]
    [InlineData("huber maria", new[] { "Maria Huber" })]
    [InlineData("xyz", new string[0])]
    public void Find_MatchesWordsOfTheNameIgnoringCaseAndAccents(string query, string[] expected)
    {
        Assert.Equal(expected, ContactPickerSearch.Find(Small, query).Contacts.Select(c => c.Name));
    }

    [Theory]
    [InlineData("ärzte", new[] { "Dr. Weber" })]
    [InlineData("freunde", new[] { "Bernd Müller" })]
    [InlineData("familie", new[] { "Anna Huber", "Maria Huber" })]
    public void Find_MatchesTheSocialGroup(string query, string[] expected)
    {
        Assert.Equal(expected, ContactPickerSearch.Find(Small, query).Contacts.Select(c => c.Name));
    }

    [Theory]
    [InlineData("664", new[] { "Anna Huber", "Maria Huber" })]
    [InlineData("0664 123", new[] { "Anna Huber" })]
    [InlineData("+43 664 77", new[] { "Maria Huber" })]
    [InlineData("0699", new[] { "Maria Huber" })]
    [InlineData("7654321", new[] { "Bernd Müller" })]
    [InlineData("5123456", new[] { "Dr. Weber" })]
    public void Find_MatchesPhoneNumbersRegardlessOfFormatting(string query, string[] expected)
    {
        Assert.Equal(expected, ContactPickerSearch.Find(Small, query).Contacts.Select(c => c.Name));
    }

    [Fact]
    public void Find_InALargeAddressBook_ListsAtMostTheLimitAndSaysThereAreMore()
    {
        var book = LargeAddressBook();

        var all = ContactPickerSearch.Find(book, null);
        Assert.Equal(ContactPickerSearch.MaxResults, all.Contacts.Count);
        Assert.True(all.HasMore);
        Assert.Equal("Kontakt 001", all.Contacts[0].Name);

        var broad = ContactPickerSearch.Find(book, "Kontakt");
        Assert.Equal(ContactPickerSearch.MaxResults, broad.Contacts.Count);
        Assert.True(broad.HasMore);
    }

    [Fact]
    public void Find_InALargeAddressBook_NarrowsDownByNameGroupAndNumber()
    {
        var book = LargeAddressBook();

        var byName = ContactPickerSearch.Find(book, "kontakt 042");
        Assert.Equal("Kontakt 042", byName.Contacts[0].Name);
        Assert.True(byName.Contacts.Count < book.Length / 10);

        var byNumber = ContactPickerSearch.Find(book, "0000599");
        Assert.Equal(["Kontakt 599"], byNumber.Contacts.Select(c => c.Name));

        var byGroup = ContactPickerSearch.Find(book, "familie", maxResults: 1000);
        Assert.Equal(200, byGroup.Contacts.Count);
        Assert.False(byGroup.HasMore);
    }

    [Fact]
    public void Find_ASearchOfAWholeLargeAddressBookIsFast()
    {
        var book = LargeAddressBook();
        var watch = System.Diagnostics.Stopwatch.StartNew();

        for (var i = 0; i < 50; i++)
        {
            _ = ContactPickerSearch.Find(book, "bekannte 5");
        }

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"50 searches took {watch.Elapsed}");
    }

    [Fact]
    public void BuildPhoneDigits_DropsFormattingAndLeadingZeros()
    {
        Assert.Equal("43664123 664123", ContactPickerSearch.BuildPhoneDigits(["+43 (664) 123", "0664/123", "---"]));
    }
}
