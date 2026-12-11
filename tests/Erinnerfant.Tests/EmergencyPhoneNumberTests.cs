using Erinnerfant.Services.Emergency;

namespace Erinnerfant.Tests;

public sealed class EmergencyPhoneNumberTests
{
    [Theory]
    [InlineData("+43 664 / 123-45 67", "+436641234567")]
    [InlineData("0664 1234567", "06641234567")]
    [InlineData("(01) 234.56.78", "012345678")]
    [InlineData(" 144 ", "144")]
    [InlineData("112", "112")]
    public void ValidNumbers_AreNormalized(string input, string expected)
    {
        Assert.True(EmergencyPhoneNumber.TryNormalize(input, out var normalized));
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12")]
    [InlineData("0664 12a4567")]
    [InlineData("0664+1234567")]
    [InlineData("1234567890123456")]
    public void InvalidNumbers_AreRejected(string? input)
    {
        Assert.False(EmergencyPhoneNumber.TryNormalize(input, out var normalized));
        Assert.Empty(normalized);
    }
}
