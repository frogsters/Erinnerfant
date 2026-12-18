using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the task bar of the start page, the tasks tab and the cleaned-up start page of issue #71.</summary>
public class Issue71TaskBarTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1, "1 Aufgabe zu erledigen")]
    [InlineData(2, "2 Aufgaben zu erledigen")]
    [InlineData(3, "3 Aufgaben zu erledigen")]
    [InlineData(12, "12 Aufgaben zu erledigen")]
    public void Text_UsesTheSingularOnlyForExactlyOneTask(int open, string expected)
    {
        Assert.Equal(expected, DashboardTaskBarViewModel.Format(open));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 0, 0)]
    [InlineData(3, 1, 0.25)]
    [InlineData(1, 3, 0.75)]
    [InlineData(0, 2, 1)]
    public void Progress_IsTheShareOfTasksDoneToday(int open, int done, double expected)
    {
        Assert.Equal(expected, DashboardTaskProgress.Create(open, done).Fraction, 3);
    }

    [Fact]
    public void Progress_TreatsNegativeCountsAsNone()
    {
        var progress = DashboardTaskProgress.Create(-1, -2);

        Assert.Equal(0, progress.Total);
        Assert.Equal(0, progress.Fraction);
    }

    [Fact]
    public void StartOfLocalDay_IsMidnightOfTheLocalDayInUtc()
    {
        var vienna = new DateTimeOffset(2026, 12, 13, 0, 30, 0, TimeSpan.FromHours(1));

        Assert.Equal(new DateTime(2026, 12, 12, 23, 0, 0, DateTimeKind.Utc), DashboardTaskProgress.StartOfLocalDayUtc(vienna));
    }

    [Fact]
    public async Task Bar_IsHiddenWithoutOpenTasks()
    {
        var bar = CreateBar(new FakeTaskCards { Done = 2 }, out _);

        await bar.LoadCommand.ExecuteAsync(null);

        Assert.False(bar.IsVisible);
        Assert.True(bar.HasNoOpenTasks);
        Assert.Equal(1, bar.Progress);
    }

    [Fact]
    public async Task Bar_CountsOpenTasksAndFillsTheLineWithTheDoneOnes()
    {
        var cards = new FakeTaskCards { Open = 3, Done = 1 };
        var bar = CreateBar(cards, out _);
        var shown = new List<bool>();
        bar.VisibilityChanged += (_, visible) => shown.Add(visible);

        await bar.LoadCommand.ExecuteAsync(null);

        Assert.True(bar.IsVisible);
        Assert.Equal("3 Aufgaben zu erledigen", bar.Text);
        Assert.Equal(0.25, bar.Progress, 3);
        Assert.Equal("1 von 4 heute erledigt", bar.ProgressText);
        Assert.Contains(bar.Text, bar.AccessibleText, StringComparison.Ordinal);
        Assert.Equal([true], shown);
    }

    [Fact]
    public async Task Bar_FollowsCardChangesOnlyWhileActive()
    {
        var cards = new FakeTaskCards { Open = 2 };
        var bar = CreateBar(cards, out _);
        await bar.LoadCommand.ExecuteAsync(null);

        bar.Activate();
        cards.Open = 1;
        cards.Done = 1;
        cards.RaiseChanged();
        await Task.Yield();
        Assert.Equal("1 Aufgabe zu erledigen", bar.Text);
        Assert.Equal(0.5, bar.Progress, 3);

        bar.Deactivate();
        cards.Open = 0;
        cards.RaiseChanged();
        await Task.Yield();
        Assert.True(bar.IsVisible);
    }

    [Fact]
    public async Task Bar_AsksForTheTasksDoneSinceTheStartOfTheLocalDay()
    {
        var cards = new FakeTaskCards();
        var bar = CreateBar(cards, out _);

        await bar.LoadCommand.ExecuteAsync(null);

        Assert.Equal(DashboardTaskProgress.StartOfLocalDayUtc(new FixedTimeProvider(Now).GetLocalNow()), cards.CompletedSince);
    }

    [Fact]
    public async Task TappingTheBar_OpensTheTasksPage()
    {
        var bar = CreateBar(new FakeTaskCards { Open = 1 }, out var navigation);

        await bar.OpenTasksCommand.ExecuteAsync(null);

        Assert.Equal([Routes.Tasks], navigation.Visited);
    }

    [Fact]
    public void StartPage_ShowsTheTaskBarDirectlyBeneathTheTodayPanel()
    {
        var bar = MainPageElement("TaskBar");
        var panel = bar.ElementsBeforeSelf().Last();

        Assert.Equal("TodayPanelView", panel.Name.LocalName);
        Assert.Equal("0,1,0,0", (string?)bar.Attribute("Margin"));
        Assert.Equal("{StaticResource DashboardTaskBar}", (string?)bar.Attribute("Style"));
        Assert.Equal("{Binding TaskBar.IsVisible}", (string?)bar.Attribute("IsVisible"));
        Assert.Contains(bar.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer" && (string?)e.Attribute("Command") == "{Binding TaskBar.OpenTasksCommand}");
        Assert.Equal("{Binding TaskBar.BarText}", (string?)MainPageElement("TaskBarText").Attribute("Text"));
    }

    [Fact]
    public void TaskBar_UsesTheAccentColorWithLightTextLikeTheHelpStrip()
    {
        Assert.Equal("{DynamicResource Primary}", StyleSetter("DashboardTaskBar", "BackgroundColor"));
        Assert.Equal("{DynamicResource TaskBarMinHeight}", StyleSetter("DashboardTaskBar", "MinimumHeightRequest"));
        Assert.Equal("{DynamicResource OnPrimary}", StyleSetter("DashboardTaskBarLabel", "TextColor"));
        Assert.Equal("{DynamicResource OnPrimary}", StyleSetter("DashboardTaskBarIconLabel", "TextColor"));
    }

    [Fact]
    public void ProgressFill_CoversTheWholeBarAndGrowsFromTheLeftWithTheProgress()
    {
        var bar = MainPageElement("TaskBar");
        var fill = MainPageElement("TaskBarProgressFill");

        Assert.Equal("TaskBar", (string?)fill.Parent!.Attribute(X + "Name"));
        Assert.Null(bar.Attribute("RowDefinitions"));
        Assert.Null(fill.Attribute("Grid.Row"));
        Assert.Null(fill.Attribute("HeightRequest"));
        Assert.Equal("{Binding TaskBar.Progress}", (string?)fill.Attribute("ScaleX"));
        Assert.Equal("0", (string?)fill.Attribute("AnchorX"));
        Assert.Equal("{DynamicResource SceneGroundProgress}", (string?)fill.Attribute("Color"));
        Assert.DoesNotContain(bar.Descendants(), e => (string?)e.Attribute(X + "Name") == "TaskBarProgress");
    }

    [Fact]
    public void StartPage_HasNoHintStackNoGreetingAndNoVisitorInvitation()
    {
        var page = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml"));

        Assert.DoesNotContain("NoticeStack", page, StringComparison.Ordinal);
        Assert.DoesNotContain("HeadsUp", page, StringComparison.Ordinal);
        Assert.DoesNotContain("Greeting", page, StringComparison.Ordinal);
        Assert.DoesNotContain("Invitation", page, StringComparison.Ordinal);
    }

    [Fact]
    public void CompactHelpButton_ShowsOnlyTheSosIcon()
    {
        var button = MainPageElement("HeaderHelpButton");

        Assert.Null(button.Attribute("Text"));
        Assert.Equal("{x:Static strings:AppResources.MainHelpButtonDescription}", (string?)button.Attribute("SemanticProperties.Description"));
        var icon = Assert.Single(button.Descendants(), e => e.Name.LocalName == "FontImageSource");
        Assert.Equal("{x:Static res:Icons.Emergency}", (string?)icon.Attribute("Glyph"));
        Assert.Equal("{DynamicResource OnEmergency}", (string?)icon.Attribute("Color"));
        Assert.Equal("{StaticResource HeaderHelpButtonMinWidth}", StyleSetter("DashboardHeaderHelpButton", "MinimumWidthRequest"));
    }

    [Theory]
    [InlineData("Controls/ContactWidgetTile.xaml")]
    [InlineData("Controls/AppWidgetTile.xaml")]
    public void TileNames_StayOnOneLineInTheSmallerCaptionSize(string file)
    {
        var name = Assert.Single(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants(), e => (string?)e.Attribute("Style") == "{StaticResource WidgetTileLabel}");

        Assert.Equal("1", (string?)name.Attribute("MaxLines"));
        Assert.Equal("TailTruncation", (string?)name.Attribute("LineBreakMode"));
        Assert.Equal("{DynamicResource FontSizeCaption}", StyleSetter("WidgetTileLabel", "FontSize"));
    }

    [Fact]
    public void Shell_HasTheTasksTabRightAfterTheStartTab()
    {
        var shell = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml"));
        var tabs = shell.Descendants().Single(e => (string?)e.Attribute(X + "Name") == "MainTabs").Elements().ToList();

        Assert.Equal("{x:Static services:Routes.Main}", (string?)tabs[0].Attribute("Route"));
        Assert.Equal("{x:Static services:Routes.Tasks}", (string?)tabs[1].Attribute("Route"));
        Assert.Equal("{x:Static strings:AppResources.NavTasks}", (string?)tabs[1].Attribute("Title"));
        Assert.Equal("{DataTemplate views:TasksPage}", (string?)tabs[1].Attribute("ContentTemplate"));
        Assert.True(tabs.Count <= 5, "Android shows at most five tabs in the bottom navigation.");
    }

    [Fact]
    public void TasksPage_ShowsTheSummaryAndEveryOpenCard()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/TasksPage.xaml")).Descendants().ToList();

        Assert.Contains(elements, e => (string?)e.Attribute("Text") == "{Binding Summary.Text}");
        Assert.Contains(elements, e => (string?)e.Attribute("Progress") == "{Binding Summary.Progress}");
        Assert.Contains(elements, e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding Feed.Cards}");
        Assert.Contains(elements, e => e.Name.LocalName == "ProactiveCardView");
    }

    [Fact]
    public async Task TasksViewModel_LoadsSummaryAndCards()
    {
        var cards = new FakeTaskCards { Open = 2 };
        var summary = CreateBar(cards, out var navigation);
        var feed = new CardFeedViewModel(cards, new FakeCardAlertCoordinator(), new FakePhoneCallLauncher(), navigation, new FakeDialogService(), new InlineUiDispatcher(), new FixedTimeProvider(Now), NullLogger<CardFeedViewModel>.Instance);
        var tasks = new TasksViewModel(summary, feed, TestDialerHint.Create());

        tasks.Activate();
        await tasks.LoadAsync();
        tasks.Deactivate();

        Assert.Equal(2, tasks.Summary.OpenCount);
    }

    private static DashboardTaskBarViewModel CreateBar(FakeTaskCards cards, out FakeNavigation navigation)
    {
        navigation = new FakeNavigation();
        return new DashboardTaskBarViewModel(cards, navigation, new InlineUiDispatcher(), new FixedTimeProvider(Now), new FakeSettingsService(), NullLogger<DashboardTaskBarViewModel>.Instance);
    }

    private static string? StyleSetter(string key, string property) =>
        (string?)XamlStyles.Find(key).Elements().SingleOrDefault(e => e.Name.LocalName == "Setter" && (string?)e.Attribute("Property") == property)?.Attribute("Value");

    private static XElement MainPageElement(string name) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml")).Descendants().Single(e => (string?)e.Attribute(X + "Name") == name);

    private sealed class FakeTaskCards : ICardService
    {
        public event EventHandler? CardsChanged;

        public int Open { get; set; }

        public int Done { get; set; }

        public DateTime? CompletedSince { get; private set; }

        public void RaiseChanged() => CardsChanged?.Invoke(this, EventArgs.Empty);

        public Task<IReadOnlyList<ProactiveCard>> GetVisibleCardsAsync() => Task.FromResult(Cards(Open, ProactiveCardStatus.Active));

        public Task<IReadOnlyList<ProactiveCard>> GetCompletedSinceAsync(DateTime fromUtc)
        {
            CompletedSince = fromUtc;
            return Task.FromResult(Cards(Done, ProactiveCardStatus.Completed));
        }

        public Task<ProactiveCard> PublishAsync(ProactiveCard card, CancellationToken cancellationToken = default) => Task.FromResult(card);

        public Task<ProactiveCard> RenewAsync(ProactiveCard card, CancellationToken cancellationToken = default) => Task.FromResult(card);

        public Task<ProactiveCard?> GetAsync(Guid cardId) => Task.FromResult<ProactiveCard?>(null);

        public Task<ProactiveCard?> FindBySourceKeyAsync(string sourceKey) => Task.FromResult<ProactiveCard?>(null);

        public Task<IReadOnlyList<ProactiveCard>> GetDismissedSinceAsync(DateTime fromUtc) => Task.FromResult(Cards(0, ProactiveCardStatus.Dismissed));

        public Task DismissAsync(Guid cardId) => Task.CompletedTask;

        public Task ParkAsync(Guid cardId, TimeSpan? duration = null) => Task.CompletedTask;

        public Task<bool> RestoreAsync(Guid cardId) => Task.FromResult(false);

        public Task CompleteAsync(Guid cardId) => Task.CompletedTask;

        public Task<int> RetireAsync(ProactiveCardType cardType, IReadOnlyCollection<string> currentSourceKeys) => Task.FromResult(0);

        private static IReadOnlyList<ProactiveCard> Cards(int count, ProactiveCardStatus status) =>
            Enumerable.Range(0, count).Select(i => new ProactiveCard { Id = Guid.NewGuid(), Title = "Aufgabe " + i, Status = status, CreatedAtUtc = Now.UtcDateTime, UpdatedAtUtc = Now.UtcDateTime }).ToList();
    }
}
