using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the always visible location tracking indicator of issue #14.</summary>
public class PlacesMarkupTests
{
    [Fact]
    public void StartPage_ShowsTheIndicatorWhileTracking()
    {
        var banner = Assert.Single(Elements("Views/MainPage.xaml", "TrackingStatusBanner"));

        Assert.Equal("{Binding TrackingIndicator.IsActive}", (string?)banner.Attribute("IsVisible"));
    }

    [Fact]
    public void PlacesPage_AlwaysShowsTheIndicator()
    {
        var banner = Assert.Single(Elements("Views/PlacesPage.xaml", "TrackingStatusBanner"));

        Assert.Null(banner.Attribute("IsVisible"));
    }

    [Fact]
    public void Indicator_IsAnnouncedWithStateAndMode()
    {
        var border = Assert.Single(Elements("Controls/TrackingStatusBanner.xaml", "Border"));

        Assert.Equal("{Binding Indicator.AccessibleText}", (string?)border.Attribute("SemanticProperties.Description"));
    }

    private static IEnumerable<XElement> Elements(string file, string name) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants().Where(e => e.Name.LocalName == name);
}
