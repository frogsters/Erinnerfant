using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Tests;

public sealed class ContactSearchTests
{
    private static readonly SocialContact[] Contacts =
        new[] { "Anna Berger", "Bernd Müller", "Clara", "Jürgen", "Maria Huber" }.Select(n => new SocialContact { DisplayName = n }).ToArray();

    [Theory]
    [InlineData("ber", new[] { "Anna Berger", "Bernd Müller", "Maria Huber" })]
    [InlineData(" MÜLLER ", new[] { "Bernd Müller" })]
    [InlineData("jurgen", new[] { "Jürgen" })]
    [InlineData("xyz", new string[0])]
    public void Find_MatchesPartOfTheNameIgnoringCaseAndAccents(string query, string[] expected)
    {
        var result = ContactSearch.Find(Contacts, query);

        Assert.Equal(expected, result.Contacts.Select(c => c.DisplayName));
        Assert.False(result.HasMore);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Find_EmptyQuery_ReturnsAllUpToTheLimit(string? query)
    {
        var result = ContactSearch.Find(Contacts, query, maxResults: 3);

        Assert.Equal(new[] { "Anna Berger", "Bernd Müller", "Clara" }, result.Contacts.Select(c => c.DisplayName));
        Assert.True(result.HasMore);
    }

    [Fact]
    public void Find_ExactlyTheLimit_HasNoMore()
    {
        Assert.False(ContactSearch.Find(Contacts, null, maxResults: Contacts.Length).HasMore);
    }
}
