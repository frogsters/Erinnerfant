using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the always visible location tracking indicator of issue #14.</summary>
public class PlacesMarkupTests
{
    [Fact]
    public void StartPage_ShowsTheIndicatorWhileTracking()
    {
        Assert.Empty(Elements("Views/MainPage.xaml", "TrackingStatusBanner"));
        var icon = Assert.Single(Elements("Views/MainPage.xaml", "Label"), e => (string?)e.Attribute(X + "Name") == "TrackingIcon");
        var titleView = Assert.Single(icon.Ancestors(), a => a.Name.LocalName == "Shell.TitleView");

        Assert.NotNull(titleView);
        Assert.Equal("{Binding TrackingIndicator.IsActive}", (string?)icon.Attribute("IsVisible"));
        Assert.Equal("{x:Static strings:AppResources.TrackingInfoTitle}", (string?)icon.Attribute("SemanticProperties.Description"));
        Assert.Equal("OnTrackingIconTapped", (string?)Assert.Single(icon.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer").Attribute("Tapped"));
        Assert.Contains(titleView.Descendants(), e => (string?)e.Attribute("Text") == "{x:Static strings:AppResources.AppTitle}");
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

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static IEnumerable<XElement> Elements(string file, string name) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants().Where(e => e.Name.LocalName == name);
}
