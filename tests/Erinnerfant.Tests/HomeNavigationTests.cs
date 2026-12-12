using System.Text.RegularExpressions;
using Erinnerfant.Services;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The home button and the "Start" entries always lead to the start page (issue #52), whatever page is open, and never
/// past the lock screen of the user tier.
/// </summary>
public sealed class HomeNavigationTests
{
    private readonly FakeStackHost _host = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeUserLock _lock = new();

    // Routes and intents

    [Theory]
    [InlineData("//MainPage", true)]
    [InlineData("MainPage", true)]
    [InlineData("//MainPage/ContactsPage", false)]
    [InlineData("//DiaryPage", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsStartPage_IsTrueOnlyForTheStartPageWithoutSubPages(string? location, bool expected) =>
        Assert.Equal(expected, HomeRoute.IsStartPage(location));

    [Theory]
    [InlineData("//MainPage", true)]
    [InlineData("//MainPage/ContactsPage", true)]
    [InlineData("//MainPageX", false)]
    [InlineData("//ListsPage/MainPage", false)]
    [InlineData(null, false)]
    public void IsInStartTab_IncludesTheSubPagesOfTheStartPage(string? location, bool expected) =>
        Assert.Equal(expected, HomeRoute.IsInStartTab(location));

    [Fact]
    public void HomeButtonIntent_IsMainWithTheHomeCategory()
    {
        Assert.True(HomeRoute.IsHomeButtonIntent(HomeRoute.MainAction, [HomeRoute.HomeCategory, "android.intent.category.DEFAULT"], launchedFromHistory: false));
    }

    [Theory]
    [InlineData("android.intent.action.MAIN", "android.intent.category.LAUNCHER", false)]
    [InlineData("android.intent.action.MAIN", null, false)]
    [InlineData("at.erinnerfant.app.action.CALL_NOTE", "android.intent.category.HOME", false)]
    [InlineData(null, "android.intent.category.HOME", false)]
    [InlineData("android.intent.action.MAIN", "android.intent.category.HOME", true)]
    public void HomeButtonIntent_IgnoresEveryOtherLaunch(string? action, string? category, bool fromHistory)
    {
        string[]? categories = category is null ? null : [category];

        Assert.False(HomeRoute.IsHomeButtonIntent(action, categories, fromHistory));
    }

    // Service

    [Fact]
    public async Task GoHome_FromAnotherTab_EmptiesTheStacksAndShowsTheStartPage()
    {
        _host.Location = "//ListsPage/ListDetailPage";
        _host.Modals = 1;
        _host.Pushed = 2;

        await CreateService().GoHomeAsync();

        Assert.Equal(0, _host.Modals);
        Assert.Equal(0, _host.Pushed);
        Assert.Equal([Routes.Main], _navigation.Visited);
    }

    [Fact]
    public async Task GoHome_OnASubPageOfTheStartTab_NeedsNoFurtherNavigationAfterEmptyingTheStack()
    {
        _host.Location = "//MainPage/ContactsPage";
        _host.Pushed = 1;

        await CreateService().GoHomeAsync();

        Assert.Equal(1, _host.PopAllCalls);
        Assert.Equal("//MainPage", _host.Location);
        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public async Task GoHome_OnTheStartPage_ChangesNothing()
    {
        _host.Location = "//MainPage";

        await CreateService().GoHomeAsync();

        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public async Task GoHome_WhileTheLockScreenIsShown_DoesNothing()
    {
        _lock.IsLocked = true;
        _host.Location = "//MainPage";
        _host.Modals = 1;

        await CreateService().GoHomeAsync();

        Assert.Equal(1, _host.Modals);
        Assert.Equal(0, _host.PopAllCalls);
        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public async Task GoHome_WhenTheLockScreenAppearsMeanwhile_KeepsTheLockScreenModal()
    {
        _host.Location = "//DiaryPage";
        _host.Modals = 2;
        _host.AfterModalPop = () => _lock.IsLocked = true;

        await CreateService().GoHomeAsync();

        Assert.Equal(1, _host.Modals);
    }

    [Fact]
    public async Task GoHome_BeforeTheShellIsShown_DoesNothing()
    {
        _host.Location = null;

        await CreateService().GoHomeAsync();

        Assert.Equal(0, _host.PopAllCalls);
        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public async Task GoHome_WhenTheStacksCannotBeEmptied_NeverThrows()
    {
        _host.Location = "//DiaryPage";
        _host.Failure = new InvalidOperationException("stack broken");

        await CreateService().GoHomeAsync();

        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public async Task GoHome_WhileAnotherRequestRuns_DropsTheSecondOne()
    {
        _host.Location = "//DiaryPage";
        var gate = new TaskCompletionSource();
        _host.PopAllGate = gate.Task;
        var service = CreateService();

        var first = service.GoHomeAsync();
        await service.GoHomeAsync();
        gate.SetResult();
        await first;

        Assert.Equal(1, _host.PopAllCalls);
        Assert.Equal([Routes.Main], _navigation.Visited);
    }

    [Fact]
    public async Task GoHome_CanRunAgainAfterTheFirstRequestFinished()
    {
        _host.Location = "//DiaryPage";
        var service = CreateService();

        await service.GoHomeAsync();
        _host.Location = "//DiaryPage";
        await service.GoHomeAsync();

        Assert.Equal(2, _navigation.Visited.Count);
    }

    // Wiring

    [Fact]
    public void AndroidHomeButton_IsForwardedOnCreateAndOnNewIntentWithoutTouchingTheOtherIntents()
    {
        var activity = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MainActivity.cs"));

        Assert.Single(Regex.Matches(activity, @"ForwardHomeButton\(intent\);"));
        Assert.Single(Regex.Matches(activity, @"ForwardHomeButton\(Intent\);"));
        Assert.Single(Regex.Matches(activity, @"ForwardCallNoteRequest\(intent\);"));
        Assert.Contains("HomeRoute.IsHomeButtonIntent(intent.Action, intent.Categories", activity, StringComparison.Ordinal);
        Assert.Contains("LaunchedFromHistory", activity, StringComparison.Ordinal);
        Assert.Contains("LaunchMode = LaunchMode.SingleTask", activity, StringComparison.Ordinal);
    }

    [Fact]
    public void StartTab_ResetsTheStacksWhenItIsChosenFromAnotherTab()
    {
        var shell = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml.cs"));

        Assert.Contains("HomeRoute.IsInStartTab(e.Current?.Location?.OriginalString)", shell, StringComparison.Ordinal);
        Assert.Contains("home.GoHomeAsync()", shell, StringComparison.Ordinal);
        Assert.Contains("ShellNavigationSource.ShellItemChanged", shell, StringComparison.Ordinal);
    }

    [Fact]
    public void HomeServices_AreRegisteredOnce()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Single(Regex.Matches(program, @"AddSingleton<IHomeNavigationService, HomeNavigationService>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<INavigationStackHost, ShellNavigationStackHost>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IExternalAppPolicy, KioskExternalAppPolicy>"));
    }

    private HomeNavigationService CreateService() =>
        new(_host, _navigation, _lock, NullLogger<HomeNavigationService>.Instance);

    private sealed class FakeStackHost : INavigationStackHost
    {
        public string? Location { get; set; } = "//MainPage";

        public int Modals { get; set; }

        public int Pushed { get; set; }

        public int PopAllCalls { get; private set; }

        public Exception? Failure { get; set; }

        public Task? PopAllGate { get; set; }

        public Action? AfterModalPop { get; set; }

        public string? CurrentLocation => Location;

        public Task DismissModalPagesAsync(Func<bool> mustKeep)
        {
            ThrowIfFailing();
            while (Modals > 0 && !mustKeep())
            {
                Modals--;
                AfterModalPop?.Invoke();
            }

            return Task.CompletedTask;
        }

        public async Task PopAllToRootAsync()
        {
            PopAllCalls++;
            ThrowIfFailing();
            if (PopAllGate is not null)
            {
                await PopAllGate;
            }

            Pushed = 0;
            if (HomeRoute.IsInStartTab(Location))
            {
                Location = "//MainPage";
            }
        }

        private void ThrowIfFailing()
        {
            if (Failure is not null)
            {
                throw Failure;
            }
        }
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
