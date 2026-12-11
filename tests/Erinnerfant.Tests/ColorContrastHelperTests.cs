using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

public class ColorContrastHelperTests
{
    [Theory]
    [InlineData("#000000", "#FFFFFF", 21.0)]
    [InlineData("#FFFFFF", "#000000", 21.0)]
    [InlineData("#1D5BBF", "#FFFFFF", 6.36)]
    [InlineData("#1A1F26", "#F6F7F9", 15.45)]
    public void ContrastRatio_MatchesKnownPairs(string first, string second, double expected)
    {
        var ratio = ColorContrastHelper.ContrastRatio(RgbColor.Parse(first), RgbColor.Parse(second));

        Assert.Equal(expected, ratio, precision: 2);
    }

    [Fact]
    public void MeetsContrast_UsesTheRequiredMinimum()
    {
        var primary = RgbColor.Parse("#1D5BBF");

        Assert.True(ColorContrastHelper.MeetsContrast(primary, RgbColor.White, ColorContrastHelper.NormalText));
        Assert.False(ColorContrastHelper.MeetsContrast(primary, RgbColor.White, ColorContrastHelper.Enhanced));
    }

    [Theory]
    [InlineData("#FFFFFF", "#000000")]
    [InlineData("#000000", "#FFFFFF")]
    [InlineData("#1D5BBF", "#FFFFFF")]
    public void BestOfBlackAndWhite_PicksTheMoreContrastingEnd(string background, string expected)
    {
        Assert.Equal(RgbColor.Parse(expected), ColorContrastHelper.BestOfBlackAndWhite(RgbColor.Parse(background)));
    }

    [Fact]
    public void EnsureContrast_KeepsReadableColorsUnchanged()
    {
        var foreground = RgbColor.Parse("#1A1F26");
        var background = RgbColor.Parse("#F6F7F9");

        Assert.Equal(foreground, ColorContrastHelper.EnsureContrast(foreground, background, ColorContrastHelper.NormalText));
    }

    [Theory]
    [InlineData("#90CAF9", "#FFFFFF")]
    [InlineData("#B0BEC5", "#FFFFFF")]
    [InlineData("#455A64", "#000000")]
    public void EnsureContrast_RaisesLowContrastInputsToAccessibleForegrounds(string foregroundHex, string backgroundHex)
    {
        var foreground = RgbColor.Parse(foregroundHex);
        var background = RgbColor.Parse(backgroundHex);

        var adjusted = ColorContrastHelper.EnsureContrast(foreground, background, ColorContrastHelper.NormalText);

        Assert.True(ColorContrastHelper.MeetsContrast(adjusted, background, ColorContrastHelper.NormalText));
        Assert.NotEqual(foreground, adjusted);
    }

    [Fact]
    public void EnsureContrast_FallsBackToBlackOrWhiteWhenNeeded()
    {
        var mid = RgbColor.Parse("#808080");

        var adjusted = ColorContrastHelper.EnsureContrast(mid, mid, ColorContrastHelper.NormalText);

        Assert.True(ColorContrastHelper.MeetsContrast(adjusted, mid, ColorContrastHelper.NormalText));
    }

    [Theory]
    [InlineData("#1D5BBF")]
    [InlineData("#FFFFFF")]
    [InlineData("#0F1318")]
    public void RgbColor_RoundTripsThroughHex(string hex)
    {
        Assert.True(RgbColor.TryParse(hex, out var color));
        Assert.Equal(hex, color.ToHex());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1D5BBF")]
    [InlineData("#GG0000")]
    [InlineData("#123")]
    public void RgbColor_RejectsInvalidHex(string? hex)
    {
        Assert.False(RgbColor.TryParse(hex, out _));
    }

    [Fact]
    public void FromArgb_IgnoresAlpha()
    {
        Assert.Equal(RgbColor.Parse("#1D5BBF"), RgbColor.FromArgb(unchecked((int)0xFF1D5BBF)));
        Assert.Equal(RgbColor.Parse("#1D5BBF"), RgbColor.FromArgb(0x101D5BBF));
        Assert.Equal(RgbColor.Parse("#1D5BBF"), RgbColor.Parse("#801D5BBF"));
    }

    [Fact]
    public void Blend_InterpolatesChannels()
    {
        Assert.Equal(RgbColor.Parse("#808080"), RgbColor.Black.Blend(RgbColor.White, 0.5));
        Assert.Equal(RgbColor.White, RgbColor.Black.Blend(RgbColor.White, 1));
        Assert.Equal(RgbColor.Black, RgbColor.Black.Blend(RgbColor.White, 0));
    }
}
