using System.Xml.Linq;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the contact grid of the start page against stacking all contacts in one column and overly wide names
/// (issues #41, #42): equal columns without a bound column string, ellipsis names and avatars that fit narrow columns.
/// </summary>
public sealed class ContactGridLayoutTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static XDocument Load(string file) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file));

    [Fact]
    public void ContactTileName_IsCutWithAnEllipsisAtTheColumnWidth()
    {
        var name = Assert.Single(Load("Controls/ContactWidgetTile.xaml").Descendants(), e => (string?)e.Attribute("Text") == "{Binding Name, Converter={StaticResource TileLabelText}}");

        Assert.Equal("TailTruncation", (string?)name.Attribute("LineBreakMode"));
        Assert.Equal("1", (string?)name.Attribute("MaxLines"));
        Assert.Equal("Fill", (string?)name.Attribute("HorizontalOptions"));
        Assert.Equal("Center", (string?)name.Attribute("HorizontalTextAlignment"));
    }

    [Fact]
    public void UniformColumnGrid_BuildsEqualStarColumnsAndPutsEveryChildIntoItsOwnColumn()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Controls/UniformColumnGrid.cs"));

        Assert.Contains("class UniformColumnGrid : Grid", code, StringComparison.Ordinal);
        Assert.Contains("new ColumnDefinition(GridLength.Star)", code, StringComparison.Ordinal);
        Assert.Contains("SetColumn(view, index)", code, StringComparison.Ordinal);
        Assert.Contains("ChildAdded +=", code, StringComparison.Ordinal);
        Assert.Contains("ChildRemoved +=", code, StringComparison.Ordinal);
    }

    [Fact]
    public void ContactRows_AreUniformColumnGridsOfTheTextSizeColumnCountWithTheTileAsItemTemplate()
    {
        var elements = Load("Views/MainPage.xaml").Descendants().ToList();
        var grid = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "ContactsGrid");
        var row = Assert.Single(grid.Descendants(), e => e.Name.LocalName == "UniformColumnGrid");

        Assert.Equal("{Binding Columns}", (string?)row.Attribute("ColumnCount"));
        Assert.Contains(row.Descendants(), e => e.Name.LocalName == "ContactWidgetTile");
        Assert.DoesNotContain(row.Descendants(), e => (string?)e.Attribute("Grid.Column") is not null);
    }

    [Fact]
    public void ContactTile_SizesAvatarAndBadgeFromItsColumnWidth()
    {
        var xaml = Load("Controls/ContactWidgetTile.xaml").Descendants().ToList();
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Controls/ContactWidgetTile.xaml.cs"));

        Assert.Contains(xaml, e => (string?)e.Attribute(X + "Name") == "AvatarArea");
        Assert.Contains(xaml, e => (string?)e.Attribute(X + "Name") == "AvatarBorder");
        Assert.Contains(xaml, e => (string?)e.Attribute(X + "Name") == "MoreButton");
        Assert.Contains("_size.TryUpdate(Width, out var size)", code, StringComparison.Ordinal);
        Assert.Contains("MoreButton.Scale", code, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(170)]
    [InlineData(115)]
    [InlineData(92)]
    public void WideColumns_KeepTheFullSizeAvatarAndBadge(double width)
    {
        var size = ContactTileMetrics.ForColumnWidth(width);

        Assert.Equal(ContactTileMetrics.MaxAvatarSize, size.AvatarSize);
        Assert.Equal(ContactTileMetrics.FullAreaWidth, size.AreaWidth);
        Assert.Equal(1, size.BadgeScale);
    }

    [Theory]
    [InlineData(360, 5)]
    [InlineData(412, 5)]
    [InlineData(412, 4)]
    [InlineData(360, 4)]
    public void NarrowColumns_FitAvatarAndBadgeIntoTheirColumn(double screenWidth, int columns)
    {
        const double pagePadding = 32;
        const double columnSpacing = 8;
        var columnWidth = (screenWidth - pagePadding - (columnSpacing * (columns - 1))) / columns;

        var size = ContactTileMetrics.ForColumnWidth(columnWidth);

        Assert.InRange(size.AvatarSize, ContactTileMetrics.MinAvatarSize, ContactTileMetrics.MaxAvatarSize);
        Assert.InRange(size.BadgeScale, ContactTileMetrics.MinBadgeScale, 1);
        Assert.True(size.AreaWidth <= columnWidth + 0.001, $"area {size.AreaWidth} must fit the column {columnWidth}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void UnknownWidth_GivesTheFullSize(double width)
    {
        Assert.Equal(ContactTileMetrics.MaxAvatarSize, ContactTileMetrics.ForColumnWidth(width).AvatarSize);
    }

    [Fact]
    public void AvatarSize_ShrinksMonotonicallyWithTheColumnWidth()
    {
        var sizes = Enumerable.Range(50, 60).Select(w => ContactTileMetrics.ForColumnWidth(w).AvatarSize).ToList();

        Assert.Equal(sizes.OrderBy(s => s), sizes);
    }
}
