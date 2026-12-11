using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Tests;

public sealed class PhoneNumberMatcherTests
{
    [Theory]
    [InlineData("+43 664 1234567", "0664 1234567")]
    [InlineData("0043664/1234567", "+43 (664) 123-45-67")]
    [InlineData("+43 1 5123456", "01 5123456")]
    [InlineData("06641234567", "6641234567")]
    [InlineData("+49 30 1234567", "030 1234567")]
    public void SameLine_InDifferentNotations_Matches(string first, string second)
    {
        Assert.True(PhoneNumberMatcher.AreSame(first, second));
        Assert.True(PhoneNumberMatcher.AreSame(second, first));
        Assert.Equal(PhoneNumberMatcher.GetMatchKey(first), PhoneNumberMatcher.GetMatchKey(second));
    }

    [Theory]
    [InlineData("+43 664 1234567", "+43 664 7654321")]
    [InlineData("+43 664 1234567", "+43 676 1234567")]
    [InlineData("0664 1234567", "0664 1234568")]
    public void DifferentLines_DoNotMatch(string first, string second)
    {
        Assert.False(PhoneNumberMatcher.AreSame(first, second));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("112")]
    [InlineData("0800 12")]
    [InlineData("Unbekannt")]
    public void ShortOrMissingNumbers_AreNeverMatched(string? number)
    {
        Assert.Null(PhoneNumberMatcher.GetMatchKey(number));
        Assert.False(PhoneNumberMatcher.AreSame(number, number));
    }

    [Fact]
    public void MatchKey_IsTheLastSignificantDigits()
    {
        Assert.Equal("1234567", PhoneNumberMatcher.GetMatchKey("+43 664 1234567"));
        Assert.Equal("436641234567", PhoneNumberMatcher.GetSignificantDigits("0043 664 1234567"));
    }
}
