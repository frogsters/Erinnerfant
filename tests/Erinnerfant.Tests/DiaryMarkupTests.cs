using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the start page as the flat diary timeline of issue #19.</summary>
public class DiaryMarkupTests
{
    private const string MainPage = "Views/MainPage.xaml";

    [Fact]
    public void StartPage_KeepsTheLogActionAboveTheTimeline()
    {
        var elements = Descendants(MainPage).ToList();
        var logAction = elements.FindIndex(e => e.Name.LocalName == "ActionCard" && (string?)e.Attribute("Command") == "{Binding GoToLogEventCommand}");
        var timeline = elements.FindIndex(e => e.Name.LocalName == "SwipeGestureRecognizer");

        Assert.InRange(logAction, 0, timeline);
    }

    [Fact]
    public void StartPage_HeadlineIsTheShownDay()
    {
        var headline = Assert.Single(Descendants(MainPage), e => (string?)e.Attribute("SemanticProperties.HeadingLevel") == "Level1");

        Assert.Equal("{Binding Timeline.DayHeadline}", (string?)headline.Attribute("Text"));
    }

    [Fact]
    public void StartPage_HasDayArrowsAroundAProminentTodayButton()
    {
        var buttons = Descendants(MainPage)
            .Where(e => e.Name.LocalName == "Button" && ((string?)e.Attribute("Command"))?.StartsWith("{Binding Timeline.", StringComparison.Ordinal) == true)
            .ToList();
        var commands = buttons.Select(b => (string?)b.Attribute("Command")).ToList();

        Assert.Equal(
            new[] { "{Binding Timeline.PreviousDayCommand}", "{Binding Timeline.GoToTodayCommand}", "{Binding Timeline.NextDayCommand}" },
            commands);
        Assert.Equal("{StaticResource PrimaryButton}", (string?)buttons[1].Attribute("Style"));
        Assert.All(new[] { buttons[0], buttons[2] }, arrow => Assert.Equal("{StaticResource IconButton}", (string?)arrow.Attribute("Style")));
    }

    [Theory]
    [InlineData("Left", "{Binding Timeline.NextDayCommand}")]
    [InlineData("Right", "{Binding Timeline.PreviousDayCommand}")]
    public void StartPage_SwipesBrowseLikeTheArrows(string direction, string command)
    {
        var swipe = Assert.Single(Descendants(MainPage), e => e.Name.LocalName == "SwipeGestureRecognizer" && (string?)e.Attribute("Direction") == direction);

        Assert.Equal(command, (string?)swipe.Attribute("Command"));
    }

    [Fact]
    public void StartPage_PreviewsYesterdayAndOpensItOnTap()
    {
        var tap = Assert.Single(Descendants(MainPage), e => e.Name.LocalName == "TapGestureRecognizer");

        Assert.Equal("{Binding Timeline.ShowYesterdayCommand}", (string?)tap.Attribute("Command"));
        Assert.Contains(Descendants(MainPage), e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding Timeline.YesterdayPreview}");
    }

    [Fact]
    public void StartPage_NoLongerOffersTheOldRecallOrUpcomingAppointments()
    {
        var markup = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath(MainPage));

        Assert.DoesNotContain("Recall", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("MainUpcomingAppointments", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void RecallScreen_IsRemovedWithItsRoute()
    {
        Assert.DoesNotContain(typeof(Services.Routes).GetFields(), f => f.Name.Contains("Recall", StringComparison.Ordinal));
        Assert.DoesNotContain("RecallPage", File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs")), StringComparison.Ordinal);
    }

    private static IEnumerable<XElement> Descendants(string file) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants();
}
