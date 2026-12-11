using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the calm start page (dashboard) of issue #25 with its optional diary widget.</summary>
public class DashboardMarkupTests
{
    private const string MainPage = "Views/MainPage.xaml";

    [Fact]
    public void DiaryWidget_IsHiddenWithTheDiaryFeature()
    {
        Assert.Equal("{Binding DiaryWidget.IsAvailable}", (string?)Widget().Attribute("IsVisible"));
    }

    [Fact]
    public void DiaryWidget_UsesTheUnifiedInteractionPattern()
    {
        var widget = Widget();

        Assert.Equal("{Binding DiaryWidget.OpenDiaryCommand}", (string?)widget.Attribute("PrimaryCommand"));
        Assert.Equal("{Binding DiaryWidget.ShowActionsCommand}", (string?)widget.Attribute("SecondaryCommand"));
        Assert.Equal("{Binding DiaryWidget.PreviousDayCommand}", (string?)widget.Attribute("PreviousCommand"));
        Assert.Equal("{Binding DiaryWidget.NextDayCommand}", (string?)widget.Attribute("NextCommand"));
        Assert.Equal("{Binding DiaryWidget.AccessibleText}", (string?)widget.Attribute("Description"));
    }

    [Fact]
    public void DiaryWidget_ShowsTheSummaryInsteadOfARawList()
    {
        var widget = Widget();

        Assert.Contains(widget.Descendants(), e => (string?)e.Attribute("Text") == "{Binding DiaryWidget.SummaryText}");
        Assert.DoesNotContain(widget.Descendants(), e => e.Attribute("BindableLayout.ItemsSource") is not null);
    }

    [Fact]
    public void StartPage_OrdersLogActionHelpButtonAndDiaryWidget()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants().ToList();
        var logAction = elements.FindIndex(e => (string?)e.Attribute("Command") == "{Binding GoToLogEventCommand}");
        var help = elements.FindIndex(e => (string?)e.Attribute("Command") == "{Binding EmergencyHelp.RequestHelpCommand}");
        var widget = elements.IndexOf(Widget(elements));

        Assert.True(logAction >= 0 && logAction < help && help < widget);
    }

    private static XElement Widget(IEnumerable<XElement>? elements = null) =>
        Assert.Single(
            elements ?? XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(),
            e => e.Name.LocalName == "InteractiveWidgetCard");
}
