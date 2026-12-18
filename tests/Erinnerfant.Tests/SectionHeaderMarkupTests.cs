using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the shared calm section header of the start page and the app drawer.</summary>
public class SectionHeaderMarkupTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private const string Header = "Controls/SectionHeaderView.xaml";

    [Fact]
    public void Header_HasTheAccentLineAboveALevelTwoTitleInTheSectionStyle()
    {
        var elements = Elements(Header);
        var divider = Assert.Single(elements, e => e.Name.LocalName == "BoxView");
        var title = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "TitleLabel");

        Assert.Equal("{StaticResource DashboardSectionDivider}", (string?)divider.Attribute("Style"));
        Assert.True(elements.IndexOf(divider) < elements.IndexOf(title));
        Assert.Equal("{StaticResource DashboardSectionTitleLabel}", (string?)title.Attribute("Style"));
        Assert.Equal("Level2", (string?)title.Attribute("SemanticProperties.HeadingLevel"));
        Assert.Equal("{Binding Title}", (string?)title.Attribute("Text"));
    }

    [Fact]
    public void Header_OffersAnOptionalCalmTextActionOnTheRight()
    {
        var action = Assert.Single(Elements(Header), e => (string?)e.Attribute(X + "Name") == "ActionButton");

        Assert.Equal("1", (string?)action.Attribute("Grid.Column"));
        Assert.Equal("{StaticResource DashboardTextButton}", (string?)action.Attribute("Style"));
        Assert.Equal("{Binding ActionText}", (string?)action.Attribute("Text"));
        Assert.Equal("{Binding ActionCommand}", (string?)action.Attribute("Command"));
        Assert.Equal("{Binding HasAction}", (string?)action.Attribute("IsVisible"));
    }

    [Fact]
    public void Header_BindsToItselfAndDeclaresNoContentProperty()
    {
        var layout = Assert.Single(Elements(Header), e => (string?)e.Attribute(X + "Name") == "HeaderLayout");
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Controls/SectionHeaderView.xaml.cs"));

        Assert.Equal("{x:Reference Root}", (string?)layout.Attribute("BindingContext"));
        Assert.DoesNotContain("[ContentProperty", code, StringComparison.Ordinal);
        Assert.Contains("ActionCommand is not null", code, StringComparison.Ordinal);
    }

    [Fact]
    public void StartPage_UsesTheSharedHeaderForEverySectionAndNoLooseTitlesOrDividers()
    {
        var elements = Elements("Views/MainPage.xaml");

        Assert.Equal(8, elements.Count(e => e.Name.LocalName == "SectionHeaderView"));
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("Style") is "{StaticResource DashboardSectionTitleLabel}" or "{StaticResource DashboardSectionDivider}");
    }

    [Theory]
    [InlineData("ContactsSection")]
    [InlineData("PlacesSection")]
    [InlineData("ListsSection")]
    [InlineData("AppointmentsSection")]
    [InlineData("GalleryPhotosSection")]
    [InlineData("AppsSection")]
    public void StartPageSections_StartWithTheSharedHeader(string section)
    {
        var layout = Assert.Single(Elements("Views/MainPage.xaml"), e => (string?)e.Attribute(X + "Name") == section);

        Assert.Equal("SectionHeaderView", layout.Elements().First().Name.LocalName);
    }

    private static List<XElement> Elements(string file) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants().ToList();
}
