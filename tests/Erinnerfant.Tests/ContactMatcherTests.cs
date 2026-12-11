using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Tests;

public sealed class ContactMatcherTests
{
    private static readonly SocialContact Mama = Contact("Mama");
    private static readonly SocialContact Papa = Contact("Papa");
    private static readonly SocialContact AnnaOne = Contact("Anna");
    private static readonly SocialContact AnnaTwo = Contact("Anna");

    private readonly ContactMatcher _matcher = new(
        [Number(Mama, "+43 664 1234567"), Number(Mama, "01 5123456"), Number(Papa, "01 5123456")],
        [Mama, Papa, AnnaOne, AnnaTwo]);

    [Fact]
    public void Match_ByNumberInAnotherNotation_FindsTheContact()
    {
        Assert.Equal(new[] { Mama.Id }, _matcher.Match("0664/1234567", "Irgendwer"));
    }

    [Fact]
    public void Match_SharedLandline_FindsEveryContactOnTheLine()
    {
        Assert.Equal(new[] { Mama.Id, Papa.Id }, _matcher.Match("+43 1 5123456", contactName: null));
    }

    [Fact]
    public void Match_UsableNumberWithoutContact_DoesNotFallBackToTheName()
    {
        Assert.Empty(_matcher.Match("0699 9999999", "Mama"));
    }

    [Fact]
    public void Match_WithoutNumber_MatchesAUniqueNameIgnoringCase()
    {
        Assert.Equal(new[] { Papa.Id }, _matcher.Match(phoneNumber: null, " papa "));
    }

    [Theory]
    [InlineData("Anna")]
    [InlineData("Unbekannt")]
    [InlineData("  ")]
    [InlineData(null)]
    public void Match_WithoutNumber_IgnoresNamesakesAndUnknownNames(string? name)
    {
        Assert.Empty(_matcher.Match("112", name));
    }

    [Theory]
    [InlineData(null, "Mama", true)]
    [InlineData("112", "Mama", true)]
    [InlineData("0664 1234567", "Mama", false)]
    [InlineData(null, " ", false)]
    public void NeedsNameMatch_OnlyForNamedCallsWithoutUsableNumber(string? number, string? name, bool expected)
    {
        Assert.Equal(expected, ContactMatcher.NeedsNameMatch(number, name));
    }

    private static SocialContact Contact(string name) => new() { Id = Guid.NewGuid(), DisplayName = name };

    private static ContactPhoneNumber Number(SocialContact contact, string number) => new()
    {
        Id = Guid.NewGuid(),
        ContactId = contact.Id,
        Number = number,
        MatchKey = PhoneNumberMatcher.GetMatchKey(number)!
    };
}
