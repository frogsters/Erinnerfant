using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the legible place tiles of the start page (issue #67): the decorative picture of a place never lies behind
/// its name or address, neither in the grid widget nor in the list layout, and the text keeps its contrast styles.
/// </summary>
public class PlaceTileContrastTests
{

    [Fact]
    public void GridTile_DrawsThePictureInTheHeaderRowAboveNameAndAddress()
    {
        var grid = TileGrid("Controls/PlaceWidgetTile.xaml");
        var art = Art(grid);
        var name = Text(grid, "{Binding Name}");
        var address = Text(grid, "{Binding Detail}");

        // The picture stays in the header row (row 0) and spans no other row.
        Assert.Equal(0, Int(art, "Grid.Row", 0));
        Assert.Equal(1, Int(art, "Grid.RowSpan", 1));

        // Name and address start in later rows and use the full width beneath the header.
        Assert.True(Int(name, "Grid.Row", 0) > 0);
        Assert.True(Int(address, "Grid.Row", 0) > Int(name, "Grid.Row", 0));
        Assert.Equal(3, Int(name, "Grid.ColumnSpan", 1));
        Assert.Equal(3, Int(address, "Grid.ColumnSpan", 1));

        // The picture sits between the symbol and the menu button, so it never covers either of them.
        Assert.Equal(1, Int(art, "Grid.Column", 0));
        Assert.Equal(1, Int(art, "Grid.ColumnSpan", 1));
    }

    [Fact]
    public void ListTile_DrawsThePictureInItsOwnColumnRightOfTheText()
    {
        var grid = TileGrid("Views/MainPage.xaml");
        var art = Art(grid);
        var text = Assert.Single(grid.Elements(), e => e.Name.LocalName == "VerticalStackLayout");

        Assert.Equal("Auto,*,Auto,Auto", (string?)grid.Attribute("ColumnDefinitions"));
        Assert.Equal(2, Int(art, "Grid.Column", 0));
        Assert.Equal(1, Int(art, "Grid.ColumnSpan", 1));
        Assert.Equal(1, Int(text, "Grid.Column", 0));
        Assert.Equal(1, Int(text, "Grid.ColumnSpan", 1));
        Assert.True(Int(art, "Grid.Column", 0) > Int(text, "Grid.Column", 0));

        var menu = Assert.Single(grid.Elements(), e => e.Name.LocalName == "MoreActionsButton");
        Assert.True(Int(menu, "Grid.Column", 0) > Int(art, "Grid.Column", 0));
    }

    [Theory]
    [InlineData("Controls/PlaceWidgetTile.xaml")]
    [InlineData("Views/MainPage.xaml")]
    public void PlaceTiles_KeepThePictureSmallAndOnlyInTheNormalView(string file)
    {
        var art = Art(TileGrid(file));

        Assert.Equal("{DynamicResource DashboardShowDecorations}", (string?)art.Attribute("IsVisible"));
        Assert.InRange(double.Parse((string)art.Attribute("WidthRequest")!, System.Globalization.CultureInfo.InvariantCulture), 1, 48);
        Assert.InRange(double.Parse((string)art.Attribute("HeightRequest")!, System.Globalization.CultureInfo.InvariantCulture), 1, 48);
    }

    [Theory]
    [InlineData("Controls/PlaceWidgetTile.xaml")]
    [InlineData("Views/MainPage.xaml")]
    public void PlaceTiles_KeepTheHighContrastTextStyles(string file)
    {
        var grid = TileGrid(file);

        Assert.Equal("{StaticResource CardTitleLabel}", (string?)Text(grid, "{Binding Name}").Attribute("Style"));
        Assert.Equal("{StaticResource CardDetailLabel}", (string?)Text(grid, "{Binding Detail}").Attribute("Style"));

        var tile = grid.Ancestors().First(e => e.Name.LocalName == "Border");
        Assert.Equal("{StaticResource DashboardTileBorder}", (string?)tile.Attribute("Style"));
    }

    [Fact]
    public void DetailText_UsesTheSecondaryTextColorOfEveryTheme()
    {
        var detail = XamlStyles.Find("CardDetailLabel");
        var color = detail.Elements().Single(e => (string?)e.Attribute("Property") == "TextColor");

        Assert.Equal("{DynamicResource TextSecondary}", (string?)color.Attribute("Value"));
    }

    private static XElement TileGrid(string file)
    {
        var art = Assert.Single(
            XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants(),
            e => e.Name.LocalName == "PlaceTileArtView");
        return art.Parent!;
    }

    private static XElement Art(XElement grid) => Assert.Single(grid.Elements(), e => e.Name.LocalName == "PlaceTileArtView");

    private static XElement Text(XElement grid, string binding) =>
        Assert.Single(grid.Descendants(), e => e.Name.LocalName == "Label" && (string?)e.Attribute("Text") == binding);

    private static int Int(XElement element, string attribute, int fallback) =>
        int.TryParse((string?)element.Attribute(attribute), out var value) ? value : fallback;
}
