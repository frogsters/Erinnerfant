using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the One UI style settings overview and group pages (issue #74) and that their rows never sit in a
/// <c>FlexLayout</c>, whose measured height on Android can stay shorter than its content (issue #23).
/// </summary>
public class SettingsMarkupTests
{
    private const string Page = "Views/SettingsPage.xaml";
    private const string GroupPage = "Views/SettingsGroupPage.xaml";
    private const string Entry = "Controls/SettingsEntryView.xaml";

    [Fact]
    public void SettingsPages_NeverUseAFlexLayout()
    {
        Assert.DoesNotContain(Descendants(Page), e => e.Name.LocalName == "FlexLayout");
        Assert.DoesNotContain(Descendants(GroupPage), e => e.Name.LocalName == "FlexLayout");
        Assert.DoesNotContain(Descendants(Entry), e => e.Name.LocalName == "FlexLayout");
    }

    [Fact]
    public void SettingsPage_ShowsTheGroupsInOneRoundedCardWithTheSharedEntry()
    {
        var cards = Descendants(Page).Where(e => (string?)e.Attribute("Style") == "{StaticResource SettingsGroupCard}").ToList();

        // The groups come first; the setup assistant has its own card below them (issue #117).
        Assert.Equal(2, cards.Count);
        Assert.Equal(["{Binding Groups}", "{Binding SetupEntries}"], cards.Select(card =>
        {
            var list = Assert.Single(card.Descendants(), e => e.Attribute("BindableLayout.ItemsSource") is not null);
            Assert.Single(list.Descendants(), e => e.Name.LocalName == "SettingsEntryView");
            return (string?)list.Attribute("BindableLayout.ItemsSource");
        }));
    }

    [Fact]
    public void GroupPage_ShowsTheAreasInOneRoundedCardWithTheSharedEntryAndTheFixedSettingsSize()
    {
        var elements = Descendants(GroupPage);
        var card = Assert.Single(elements, e => (string?)e.Attribute("Style") == "{StaticResource SettingsGroupCard}");
        var list = Assert.Single(card.Descendants(), e => e.Attribute("BindableLayout.ItemsSource") is not null);

        Assert.Equal("{Binding Entries}", (string?)list.Attribute("BindableLayout.ItemsSource"));
        Assert.Single(list.Descendants(), e => e.Name.LocalName == "SettingsEntryView");
        Assert.Contains(elements, e => e.Name.LocalName == "SettingsSizes");
        Assert.Equal("{Binding Title}", (string?)XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(GroupPage)).Root!.Attribute("Title"));
    }

    [Fact]
    public void Entry_HasARoundIconABoldTitleAGraySubtitleAndOpensWithATapOnTheWholeRow()
    {
        var elements = Descendants(Entry);
        var row = Assert.Single(elements, e => (string?)e.Attribute("Style") == "{StaticResource SettingsEntryRow}");
        var tap = Assert.Single(row.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer");

        Assert.Equal("{Binding OpenCommand}", (string?)tap.Attribute("Command"));
        Assert.Contains(row.Descendants(), e => (string?)e.Attribute("Style") == "{StaticResource SettingsEntryIconCircle}");
        Assert.Contains(row.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Title}" && (string?)e.Attribute("Style") == "{StaticResource SettingsEntryTitleLabel}");
        Assert.Contains(row.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Subtitle}");
        Assert.Contains(elements, e => (string?)e.Attribute("Style") == "{StaticResource SettingsEntryDivider}" && (string?)e.Attribute("IsVisible") == "{Binding ShowsDivider}");
        Assert.Equal("{StaticResource ButtonMinHeight}", StyleSetter("SettingsEntryRow", "MinimumHeightRequest"));
        Assert.Equal("Bold", StyleSetter("SettingsEntryTitleLabel", "FontAttributes"));
        Assert.Equal("{DynamicResource TextSecondary}", StyleSetter("SettingsEntrySubtitleLabel", "TextColor"));
    }

    [Fact]
    public void Entry_SetsItsContentExplicitly()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Entry)).Root!;

        Assert.Equal(["ContentView.Content"], root.Elements().Select(e => e.Name.LocalName));
    }

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static string? StyleSetter(string key, string property) =>
        (string?)XamlStyles.Find(key).Elements().SingleOrDefault(e => e.Name.LocalName == "Setter" && (string?)e.Attribute("Property") == property)?.Attribute("Value");

    private static List<XElement> Descendants(string file) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants().ToList();
}
