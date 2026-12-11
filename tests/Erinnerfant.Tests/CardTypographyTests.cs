using Erinnerfant.Models;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Guards the font size cap at "Groß" and the constant height of the proactive cards of issue #24.</summary>
public sealed class CardTypographyTests
{
    /// <summary>Generous line height of a label relative to its font size, as rendered on Android.</summary>
    private const double LineHeightFactor = 1.25;

    public static TheoryData<TextScale> AllTiers => new(Enum.GetValues<TextScale>());

    [Fact]
    public void Cap_IsTheLargeTier()
    {
        Assert.Equal(TextScale.Large, CardTypography.MaxTextScale);
        Assert.Equal(ThemeResolver.GetFontScale(TextScale.Large), CardTypography.MaxFontScale);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, 0.75)]
    [InlineData(TextScale.Small, 0.85)]
    [InlineData(TextScale.Normal, 1.0)]
    [InlineData(TextScale.Large, 1.2)]
    [InlineData(TextScale.ExtraLarge, 1.2)]
    public void FontScale_FollowsTheTierUpToLarge(TextScale scale, double expected)
    {
        Assert.Equal(expected, CardTypography.GetFontScale(scale, systemFontScale: 1.0), 3);
    }

    [Fact]
    public void ExtraLarge_StaysFullSizeOutsideTheCards()
    {
        Assert.Equal(1.4, ThemeResolver.GetEffectiveFontScale(TextScale.ExtraLarge, 1.0), 3);
        Assert.Equal(1.2, CardTypography.GetFontScale(TextScale.ExtraLarge, 1.0), 3);
    }

    [Theory]
    [InlineData(TextScale.Normal, 1.3, 1.2)]
    [InlineData(TextScale.ExtraLarge, 2.0, 1.2)]
    [InlineData(TextScale.Small, 1.1, 0.935)]
    [InlineData(TextScale.ExtraLarge, 0.85, 1.19)]
    public void FontScale_IncludesTheSystemFontScaleUnderTheSameCap(TextScale scale, double system, double expected)
    {
        Assert.Equal(expected, CardTypography.GetFontScale(scale, system), 3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidSystemFontScale_CountsAsOne(double system)
    {
        Assert.Equal(1.0, CardTypography.GetFontScale(TextScale.Normal, system), 3);
    }

    [Theory]
    [MemberData(nameof(AllTiers))]
    public void CardHeight_FitsTheTitleAndTwoTextLinesAtEveryTier(TextScale scale)
    {
        var fonts = ThemeSizeResources.FontSizes();
        var spacing = ThemeSizeResources.Spacing();
        var cardScale = CardTypography.GetFontScale(scale, 1.0);
        var spacingScale = SizeScaler.GetSpacingScale(scale);

        var padding = spacing["CardPadding"].Max() * spacingScale * 2;
        var title = SizeScaler.ScaleFontSize(fonts["FontSizeBody"], cardScale) * LineHeightFactor;
        var text = SizeScaler.ScaleFontSize(fonts["FontSizeSecondary"], cardScale) * LineHeightFactor * 2;
        var gap = spacing["SpacingXS"][0] * spacingScale;

        Assert.True(padding + title + gap + text <= CardTypography.CardHeight, $"Card content needs {padding + title + gap + text} at {scale}.");
        Assert.True(padding + CardTypography.AvatarSize <= CardTypography.CardHeight);
    }

    [Fact]
    public void GetKey_PrefixesTheFontSizeKey()
    {
        Assert.Equal("CardFontSizeBody", CardTypography.GetKey("FontSizeBody"));
        Assert.Throws<ArgumentException>(() => CardTypography.GetKey(" "));
    }
}
