using System.Xml.Linq;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Tests;

/// <summary>Guards the icon-only importance rating and the grayed-out inactive contacts of issue #18.</summary>
public class ContactsMarkupTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Fact]
    public void ContactCard_GraysOutInactiveContactsWithAHint()
    {
        var card = Assert.Single(Elements("Views/ContactsPage.xaml", "DataTemplate"), t => (string?)t.Attribute(Xaml + "Key") == "ContactCardTemplate");

        var trigger = Assert.Single(card.Descendants(), e => e.Name.LocalName == "DataTrigger");
        Assert.Equal("{Binding IsActive}", (string?)trigger.Attribute("Binding"));
        Assert.Equal("False", (string?)trigger.Attribute("Value"));
        Assert.Contains(trigger.Elements(), s => (string?)s.Attribute("Property") == "Opacity");

        var hint = Assert.Single(card.Descendants(), e => ((string?)e.Attribute("Text"))?.Contains(nameof(AppResources.ContactInactiveHint)) == true);
        Assert.Equal("{Binding IsInactive}", (string?)hint.Attribute("IsVisible"));
    }

    [Fact]
    public void ContactsPage_ShowsBothListsWithTheSameCard()
    {
        var lists = Elements("Views/ContactsPage.xaml", "VerticalStackLayout")
            .Where(e => (string?)e.Attribute("BindableLayout.ItemTemplate") == "{StaticResource ContactCardTemplate}");

        Assert.Equal(2, lists.Count());
    }

    [Fact]
    public void ImportanceRating_IsShownAsIconsWithAnAccessibleNameOnly()
    {
        var selector = Assert.Single(Elements("Views/ContactEditPage.xaml", "HorizontalStackLayout"));
        Assert.Equal("{Binding ImportanceChoices.Options}", (string?)selector.Attribute("BindableLayout.ItemsSource"));

        var labels = selector.Descendants().Where(e => e.Name.LocalName == "Label").ToList();
        Assert.Equal("{Binding Glyph}", (string?)Assert.Single(labels).Attribute("Text"));
        Assert.Equal("{StaticResource IconLabel}", (string?)labels[0].Attribute("Style"));

        var option = Assert.Single(selector.Descendants(), e => e.Name.LocalName == "Border");
        Assert.Equal("{Binding AccessibleName}", (string?)option.Attribute("SemanticProperties.Description"));
        Assert.NotNull(option.Attribute("MinimumWidthRequest"));
    }

    [Fact]
    public void HardDelete_IsOfferedForInactiveContactsOnly()
    {
        var delete = Assert.Single(Elements("Views/ContactEditPage.xaml", "Button"), b => (string?)b.Attribute("Command") == "{Binding DeleteCommand}");

        Assert.Equal("{Binding IsInactive}", (string?)delete.Attribute("IsVisible"));
    }

    [Fact]
    public void DiaryPage_ShowsTheReminderTextOnlyWhenOneIsDue()
    {
        var reminder = Assert.Single(Elements("Views/DiaryPage.xaml", "Label"), l => (string?)l.Attribute("Text") == "{Binding ContactReminder}");
        var card = reminder.Ancestors().First(e => e.Name.LocalName == "Border");

        Assert.Equal("{Binding HasContactReminder}", (string?)card.Attribute("IsVisible"));
    }

    [Theory]
    [InlineData(nameof(AppResources.ContactImportanceUnmarked))]
    [InlineData(nameof(AppResources.ContactImportanceStar))]
    [InlineData(nameof(AppResources.ContactImportanceHeart))]
    [InlineData(nameof(AppResources.ContactEditImportanceHint))]
    public void ImportanceTexts_ContainNoNumbers(string resource)
    {
        var text = AppResources.ResourceManager.GetString(resource);

        Assert.False(string.IsNullOrWhiteSpace(text));
        Assert.DoesNotContain(text, char.IsDigit);
    }

    private static IEnumerable<XElement> Elements(string file, string name) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants().Where(e => e.Name.LocalName == name);
}
