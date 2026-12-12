using Erinnerfant.Models;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>Guards the central text size to column count mapping and its use by the games and contacts grids (issue #41).</summary>
public sealed class ResponsiveGridColumnsTests
{
    [Theory]
    [InlineData(TextScale.ExtraSmall, 2)]
    [InlineData(TextScale.Small, 2)]
    [InlineData(TextScale.Normal, 2)]
    [InlineData(TextScale.Large, 1)]
    [InlineData(TextScale.ExtraLarge, 1)]
    public void GamesProfile_UsesTwoColumnsUpToNormalTextAndOneForLargeText(TextScale scale, int columns)
    {
        Assert.Equal(columns, ResponsiveGridColumns.Games.GetColumns(scale));
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, 2)]
    [InlineData(TextScale.Small, 2)]
    [InlineData(TextScale.Normal, 2)]
    [InlineData(TextScale.Large, 1)]
    [InlineData(TextScale.ExtraLarge, 1)]
    public void ContactsProfile_UsesTwoColumnsUpToNormalTextAndOneForLargeText(TextScale scale, int columns)
    {
        Assert.Equal(columns, ResponsiveGridColumns.Contacts.GetColumns(scale));
    }

    [Fact]
    public void EveryTextSize_HasAColumnCount()
    {
        Assert.Equal(5, Enum.GetValues<TextScale>().Length);
        Assert.All(Enum.GetValues<TextScale>(), scale =>
        {
            Assert.True(ResponsiveGridColumns.Games.GetColumns(scale) >= 1);
            Assert.True(ResponsiveGridColumns.Contacts.GetColumns(scale) >= 1);
        });
    }

    [Fact]
    public void CustomProfile_MapsEachTextSizeToItsOwnColumnCount()
    {
        var profile = new GridColumnProfile(ExtraSmall: 4, Small: 3, Normal: 3, Large: 2, ExtraLarge: 1);

        Assert.Equal([4, 3, 3, 2, 1], new[] { TextScale.ExtraSmall, TextScale.Small, TextScale.Normal, TextScale.Large, TextScale.ExtraLarge }.Select(profile.GetColumns));
        Assert.Equal(3, profile.GetColumns((TextScale)99));
    }
}
