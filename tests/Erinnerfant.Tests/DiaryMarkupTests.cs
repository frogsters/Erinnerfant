using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the standalone diary page with the flat timeline of issue #19.</summary>
public class DiaryMarkupTests
{
    private const string MainPage = "Views/MainPage.xaml";
    private const string DiaryPage = "Views/DiaryPage.xaml";

    [Fact]
    public void StartPage_OffersTheLogActionOnlyInTheTodayCardAndNoLongerEmbedsTheTimeline()
    {
        var elements = Descendants(MainPage).ToList();

        Assert.DoesNotContain(elements, e => e.Name.LocalName == "ActionCard" && (string?)e.Attribute("Command") == "{Binding GoToLogEventCommand}");
        Assert.All(elements.Where(e => e.Name.LocalName == "TodayPromptView"), e => Assert.Equal("{Binding TodayCard}", (string?)e.Attribute("BindingContext")));
        Assert.Contains(Descendants("Controls/TodayPromptView.xaml"), e => (string?)e.Attribute("Command") == "{Binding OpenNoteCommand}");
        Assert.DoesNotContain(elements, e => ((string?)e.Attribute("Command"))?.Contains("Timeline.", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(elements, e => ((string?)e.Attribute("BindableLayout.ItemsSource"))?.Contains("Timeline.", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void DiaryPage_ShowsTheCardFeedAboveTheTimeline()
    {
        var elements = Descendants(DiaryPage).ToList();
        var feed = elements.FindIndex(e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding Cards.Cards}");
        var card = elements.FindIndex(e => e.Name.LocalName == "ProactiveCardView");
        var timeline = elements.FindIndex(e => e.Name.LocalName == "SwipeGestureRecognizer");

        Assert.InRange(feed, 0, timeline);
        Assert.InRange(card, feed, timeline);
    }

    [Fact]
    public void DiaryPage_NoLongerHasTheSingleReminderCard()
    {
        Assert.DoesNotContain(Descendants(DiaryPage), e => e.Attributes().Any(a => a.Value.Contains("ContactReminder", StringComparison.Ordinal)));
    }

    [Fact]
    public void DiaryPage_ReportsScrollingToTheCardFeed()
    {
        var scrollView = Assert.Single(Descendants(DiaryPage), e => e.Name.LocalName == "ScrollView" && e.Attribute("Orientation") is null);

        Assert.Equal("OnScrolled", (string?)scrollView.Attribute("Scrolled"));
    }

    [Fact]
    public void DiaryPage_HeadlineIsTheShownDay()
    {
        var headline = Assert.Single(Descendants(DiaryPage), e => (string?)e.Attribute("SemanticProperties.HeadingLevel") == "Level1");

        Assert.Equal("{Binding Timeline.DayHeadline}", (string?)headline.Attribute("Text"));
    }

    [Fact]
    public void DiaryPage_HasDayArrowsAroundAProminentTodayButton()
    {
        var buttons = Descendants(DiaryPage)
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
    public void DiaryPage_SwipesBrowseLikeTheArrows(string direction, string command)
    {
        var swipe = Assert.Single(Descendants(DiaryPage), e => e.Name.LocalName == "SwipeGestureRecognizer" && (string?)e.Attribute("Direction") == direction);

        Assert.Equal(command, (string?)swipe.Attribute("Command"));
    }

    [Fact]
    public void DiaryPage_PreviewsYesterdayAndOpensItOnTap()
    {
        Assert.Single(Descendants(DiaryPage), e => e.Name.LocalName == "TapGestureRecognizer" && (string?)e.Attribute("Command") == "{Binding Timeline.ShowYesterdayCommand}");
        Assert.Contains(Descendants(DiaryPage), e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding Timeline.YesterdayPreview}");
    }

    [Theory]
    [InlineData(MainPage)]
    [InlineData(DiaryPage)]
    public void Pages_NoLongerOfferTheOldRecallOrUpcomingAppointments(string page)
    {
        var markup = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath(page));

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
