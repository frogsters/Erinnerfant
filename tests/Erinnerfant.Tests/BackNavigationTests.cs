using Erinnerfant.Services;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The Android back button follows the real navigation history (issue #59): overlays and sub-pages first, then the
/// top-level page the user came from, and never past the start page or the lock screen.
/// </summary>
public sealed class BackNavigationTests
{
    private readonly NavigationHistory _history = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeUserLock _lock = new();
    private readonly FakeHomeNavigation _home = new();

    // Locations

    [Theory]
    [InlineData("//MainPage", "MainPage")]
    [InlineData("//GamesPage/FindHugoPage", "GamesPage")]
    [InlineData("//DiaryPage?filter=calls", "DiaryPage")]
    [InlineData("DiaryPage/MorningRoutinePage?day=2026-12-13", "DiaryPage")]
    [InlineData("SettingsPage", "SettingsPage")]
    [InlineData("//", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void TopLevelRoute_IsTheFirstSegmentWithoutQuery(string? location, string? expected) =>
        Assert.Equal(expected, NavigationLocation.GetTopLevelRoute(location));

    // History

    [Fact]
    public void Diary_OpenedFromTheStartPage_ReturnsToTheStartPage()
    {
        _history.Record("//MainPage");
        _history.Record("//DiaryPage?day=2026-12-13");

        Assert.Equal(Routes.Main, _history.TakeBackTarget("//DiaryPage?day=2026-12-13"));
    }

    [Fact]
    public void Diary_OpenedFromTheGamesMenu_ReturnsToTheGamesMenu()
    {
        _history.Record("//MainPage");
        _history.Record("//GamesPage");
        _history.Record("//DiaryPage?filter=calls");

        Assert.Equal(Routes.Games, _history.TakeBackTarget("//DiaryPage?filter=calls"));
        _history.Record("//GamesPage");
        Assert.Equal(Routes.Main, _history.TakeBackTarget("//GamesPage"));
    }

    [Fact]
    public void Game_ContinuedFromTheStartPage_ReturnsToTheStartPageFromTheGamesMenu()
    {
        // The game itself sits on the page stack of the games menu, so the shell pops it to the games menu first.
        _history.Record("//MainPage");
        _history.Record("//" + Routes.GamesFindHugo);
        _history.Record("//GamesPage");

        Assert.Equal(Routes.Main, _history.TakeBackTarget("//GamesPage"));
    }

    [Fact]
    public void LogEvent_OpenedFromTheDiary_ReturnsToTheDiary()
    {
        _history.Record("//MainPage");
        _history.Record("//DiaryPage");
        _history.Record("//LogEventPage");

        Assert.Equal(Routes.Diary, _history.TakeBackTarget("//LogEventPage"));
    }

    [Fact]
    public void SubPages_DoNotAddBackSteps()
    {
        _history.Record("//MainPage");
        _history.Record("//SettingsPage");
        _history.Record("//SettingsPage/SecuritySettingsPage");
        _history.Record("//SettingsPage/SecuritySettingsPage/PersonEditPage");
        _history.Record("//SettingsPage");

        Assert.Equal([Routes.Main, Routes.Settings], _history.Routes);
        Assert.Equal(Routes.Main, _history.TakeBackTarget("//SettingsPage"));
    }

    [Fact]
    public void RevisitingAPage_DropsThePagesVisitedAfterIt()
    {
        _history.Record("//MainPage");
        _history.Record("//DiaryPage");
        _history.Record("//ListsPage");
        _history.Record("//DiaryPage");
        _history.Record("//ListsPage");
        _history.Record("//DiaryPage");

        Assert.Equal([Routes.Main, Routes.Diary], _history.Routes);
    }

    [Fact]
    public void StartPage_ForgetsTheHistory()
    {
        _history.Record("//DiaryPage");
        _history.Record("//GamesPage");
        _history.Record("//MainPage");

        Assert.Equal([Routes.Main], _history.Routes);
    }

    [Fact]
    public void StartPage_KeepsTheSystemBehavior()
    {
        _history.Record("//MainPage");

        Assert.Null(_history.TakeBackTarget("//MainPage"));
        Assert.Null(_history.TakeBackTarget(null));
    }

    [Fact]
    public void UnknownHistory_FallsBackToTheStartPage()
    {
        // E.g. a cold start straight into the diary by a notification.
        Assert.Equal(Routes.Main, _history.TakeBackTarget("//DiaryPage"));

        _history.Record("//GamesPage");
        Assert.Equal(Routes.Main, _history.TakeBackTarget("//GamesPage"));
    }

    [Fact]
    public void RepeatedBack_WalksTheHistoryDownToTheStartPage()
    {
        _history.Record("//MainPage");
        _history.Record("//GamesPage");
        _history.Record("//ListsPage");
        _history.Record("//DiaryPage");

        var first = _history.TakeBackTarget("//DiaryPage");
        _history.Record("//" + first);
        var second = _history.TakeBackTarget("//" + first);
        _history.Record("//" + second);
        var third = _history.TakeBackTarget("//" + second);

        Assert.Equal(new[] { Routes.Lists, Routes.Games, Routes.Main }, new[] { first, second, third });
    }

    [Fact]
    public void Clear_ForgetsEverything()
    {
        _history.Record("//MainPage");
        _history.Record("//DiaryPage");

        _history.Clear();

        Assert.Empty(_history.Routes);
    }

    // Coordinator

    [Fact]
    public void Coordinator_OnATopLevelPage_NavigatesToThePreviousPage()
    {
        var coordinator = CreateCoordinator();
        coordinator.OnNavigated("//MainPage");
        coordinator.OnNavigated("//DiaryPage");

        Assert.True(coordinator.TryHandleBack("//DiaryPage"));

        // Back to the start page goes through the home navigation, which empties every stack (issue #147).
        Assert.Equal(1, _home.HomeCount);
        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public void Coordinator_OnTheStartPage_LeavesTheBackButtonToTheSystem()
    {
        var coordinator = CreateCoordinator();
        coordinator.OnNavigated("//MainPage");

        Assert.False(coordinator.TryHandleBack("//MainPage"));
        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public void Coordinator_WhileLocked_DoesNothing()
    {
        var coordinator = CreateCoordinator();
        coordinator.OnNavigated("//MainPage");
        coordinator.OnNavigated("//DiaryPage");
        _lock.IsLocked = true;

        Assert.False(coordinator.TryHandleBack("//DiaryPage"));
        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public void Coordinator_SwallowsANavigationFailure()
    {
        var coordinator = CreateCoordinator();
        _navigation.Failure = new InvalidOperationException("boom");
        coordinator.OnNavigated("//GamesPage");

        Assert.True(coordinator.TryHandleBack("//GamesPage"));
    }

    // Wiring of the pages

    [Fact]
    public void AppShell_RecordsEveryNavigationAndHandsTheUnhandledBackButtonToTheCoordinator()
    {
        var source = ReadSource("Shell", "AppShell.xaml.cs");

        Assert.Contains("_back.OnNavigated(", source, StringComparison.Ordinal);
        Assert.Contains("protected override bool OnBackButtonPressed()", source, StringComparison.Ordinal);
        Assert.Contains("base.OnBackButtonPressed()", source, StringComparison.Ordinal);
        Assert.Contains("_back.TryHandleBack(", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ImagePuzzlePage")]
    [InlineData("FindHugoPage")]
    [InlineData("DiceQuizPage")]
    [InlineData("StroopPage")]
    [InlineData("SimonSaysPage")]
    [InlineData("ReactionTestPage")]
    [InlineData("DrawingPage")]
    [InlineData("RecallQuizPage")]
    public void GamePages_LeaveThroughTheirLeaveCommand(string page)
    {
        var source = ReadSource("CodeBehind", "Views", page + ".xaml.cs");

        // Issue #136: the Android back button goes through the shared game frame, which opens the pause overlay while a round runs.
        Assert.Contains("protected override bool OnBackButtonPressed()", source, StringComparison.Ordinal);
        Assert.Contains("Scaffold.HandleBackAsync()", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Routes.GamesImagePuzzle)]
    [InlineData(Routes.GamesFindHugo)]
    [InlineData(Routes.GamesDiceQuiz)]
    [InlineData(Routes.GamesStroop)]
    [InlineData(Routes.GamesSimonSays)]
    [InlineData(Routes.GamesReactionTest)]
    [InlineData(Routes.GamesDrawing)]
    public void GameLocations_SitBelowTheGamesMenu(string location) =>
        Assert.Equal(Routes.Games, NavigationLocation.GetTopLevelRoute(location));

    [Fact]
    public void GamesMenu_PushesTheGamesOntoItsOwnStack()
    {
        var source = ReadSource("Navigation", "GamesViewModel.cs");

        Assert.Contains("_navigation.PushAsync(GetRoute(", source, StringComparison.Ordinal);
        Assert.DoesNotContain("_navigation.GoToAsync(GetRoute(", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("MainPage.xaml.cs", "Menus.CloseCommand", "Lists.CloseOverlayCommand", "Apps.CloseDrawerCommand")]
    [InlineData("DiaryPage.xaml.cs", "Viewer.CloseCommand")]
    public void PagesWithOverlays_CloseThemBeforeLeaving(string file, params string[] closeCommands)
    {
        var source = ReadSource("CodeBehind", "Views", file);
        var body = source[source.IndexOf("protected override bool OnBackButtonPressed()", StringComparison.Ordinal)..];

        foreach (var command in closeCommands)
        {
            Assert.Contains(command, body, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AbsoluteLocations_NeverPointAtASubPageAlone()
    {
        // Shell cannot show a registered sub-page as the only page, so absolute locations name their top-level parent.
        Assert.Equal(Routes.Settings, NavigationLocation.GetTopLevelRoute(Routes.SettingsQuickLaunch));
        Assert.Equal(Routes.Settings, NavigationLocation.GetTopLevelRoute(Routes.SettingsSetup));
    }

    [Fact]
    public void LogEvent_ReturnsToThePageItWasOpenedFrom()
    {
        var source = ReadSource("Navigation", "LogEventViewModel.cs");

        Assert.Contains("_navigation.GoBackAsync()", source, StringComparison.Ordinal);
        Assert.DoesNotContain("GoToAsync(Routes.Main)", source, StringComparison.Ordinal);
    }

    private BackNavigationCoordinator CreateCoordinator() =>
        new(_history, _navigation, _home, _lock, NullLogger<BackNavigationCoordinator>.Instance);

    private static string ReadSource(params string[] parts) =>
        File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath(parts));

    private sealed class FakeHomeNavigation : IHomeNavigationService
    {
        public int HomeCount { get; private set; }

        public Task GoHomeAsync()
        {
            HomeCount++;
            return Task.CompletedTask;
        }

        public Task ApplyPendingHomeAsync() => Task.CompletedTask;
    }

    private sealed class FakeNavigation : INavigationService
    {
        public List<string> Visited { get; } = [];

        public Exception? Failure { get; set; }

        public Task GoToAsync(string route)
        {
            if (Failure is not null)
            {
                return Task.FromException(Failure);
            }

            Visited.Add(route);
            return Task.CompletedTask;
        }

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task GoBackAsync() => Task.CompletedTask;
    }

    private sealed class FakeUserLock : IUserLockService
    {
        public bool IsLocked { get; set; }

        public event EventHandler? StateChanged
        {
            add { }
            remove { }
        }

        public Task<bool> LockIfEnabledAsync() => Task.FromResult(IsLocked);

        public Task<bool> IsBiometricUnlockAvailableAsync() => Task.FromResult(false);

        public Task<BiometricAuthResult> TryUnlockWithBiometricsAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PinVerificationResult> UnlockWithPinAsync(string userPin) => throw new NotSupportedException();
    }
}
