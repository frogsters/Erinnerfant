using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the tappable tiles of the settings start page (issue #23): in 1.8 a tap on a tile did nothing, because the
/// tiles sat in a <c>FlexLayout</c>, whose measured height on Android can stay shorter than its tiles, so taps outside
/// that height never reach them. The tiles now sit in plain Grid rows.
/// </summary>
public class SettingsMarkupTests
{
    private const string Page = "Views/SettingsPage.xaml";
    private const string Tile = "Controls/SettingsTileView.xaml";

    [Fact]
    public void SettingsPage_NeverPutsTilesIntoAFlexLayout()
    {
        Assert.DoesNotContain(Descendants(Page), e => e.Name.LocalName == "FlexLayout");
        Assert.DoesNotContain(Descendants(Tile), e => e.Name.LocalName == "FlexLayout");
    }

    [Fact]
    public void SettingsPage_ShowsTheTilesInGridRowsOfTwoColumns()
    {
        var template = Assert.Single(Descendants(Page), e => e.Name.LocalName == "DataTemplate");
        Assert.Equal("vm:SettingsTileRowViewModel", (string?)template.Attribute(X + "DataType"));

        var row = Assert.Single(template.Elements());
        Assert.Equal("Grid", row.Name.LocalName);
        Assert.Equal("*,*", (string?)row.Attribute("ColumnDefinitions"));

        var tiles = row.Elements().Where(e => e.Name.LocalName == "SettingsTileView").ToList();
        Assert.Equal(["{Binding Left}", "{Binding Right}"], tiles.Select(t => (string?)t.Attribute("BindingContext")));
        Assert.Equal("{Binding HasRight}", (string?)tiles[1].Attribute("IsVisible"));
    }

    [Fact]
    public void SettingsPage_BindsTheRowsOfTheViewModel()
    {
        var list = Assert.Single(Descendants(Page), e => e.Attribute("BindableLayout.ItemsSource") is not null);

        Assert.Equal("{Binding TileRows}", (string?)list.Attribute("BindableLayout.ItemsSource"));
    }

    [Fact]
    public void SettingsTile_OpensItsAreaWithATapOnTheWholeTile()
    {
        var border = Assert.Single(Descendants(Tile), e => e.Name.LocalName == "Border");
        var tap = Assert.Single(border.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer");

        Assert.Equal("{Binding OpenCommand}", (string?)tap.Attribute("Command"));
        Assert.Equal("{StaticResource SettingsTileBorder}", (string?)border.Attribute("Style"));
        Assert.Equal("vm:SettingsTileViewModel", (string?)XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Tile)).Root!.Attribute(X + "DataType"));
    }

    [Fact]
    public void SettingsTile_SetsItsTemplateExplicitly()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Tile)).Root!;

        Assert.Equal(["ContentView.Content"], root.Elements().Select(e => e.Name.LocalName));
    }

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static List<XElement> Descendants(string file) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants().ToList();
}
