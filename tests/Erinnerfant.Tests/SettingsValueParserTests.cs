using Erinnerfant.Models;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

public class SettingsValueParserTests
{
    [Theory]
    [InlineData(TextScale.Normal, 0)]
    [InlineData(TextScale.Large, 1)]
    [InlineData(TextScale.ExtraLarge, 2)]
    [InlineData(TextScale.Small, 3)]
    [InlineData(TextScale.ExtraSmall, 4)]
    public void TextScale_KeepsStableNumericValues(TextScale scale, int expected)
    {
        Assert.Equal(expected, (int)scale);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall)]
    [InlineData(TextScale.Small)]
    [InlineData(TextScale.Normal)]
    [InlineData(TextScale.Large)]
    [InlineData(TextScale.ExtraLarge)]
    public void TextScale_RoundTripsThroughStoredValue(TextScale scale)
    {
        var stored = SettingsValueParser.ToStoredValue(scale);

        Assert.True(SettingsValueParser.TryParse<TextScale>(stored, out var parsed));
        Assert.Equal(scale, parsed);
    }

    [Theory]
    [InlineData("Normal", TextScale.Normal)]
    [InlineData("Large", TextScale.Large)]
    [InlineData("ExtraLarge", TextScale.ExtraLarge)]
    [InlineData("Small", TextScale.Small)]
    public void TryParse_ReadsValuesStoredByEarlierVersions(string stored, TextScale expected)
    {
        Assert.True(SettingsValueParser.TryParse<TextScale>(stored, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [Fact]
    public void ToStoredValue_UsesTheMemberName()
    {
        Assert.Equal("Small", SettingsValueParser.ToStoredValue(TextScale.Small));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Tiny")]
    [InlineData("small")]
    [InlineData("42")]
    public void TryParse_RejectsUnknownValues(string? stored)
    {
        Assert.False(SettingsValueParser.TryParse<TextScale>(stored, out _));
    }
}
