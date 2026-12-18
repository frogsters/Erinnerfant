using System.Text.RegularExpressions;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The home button and every return to the start page always end on the start page itself (issue #147): the PIN page of
/// the caregiver area does not stay on the stack, a home press is handled once even after the activity is recreated, and
/// a home press before the shell is shown is carried out once the shell is there.
/// </summary>
public sealed class Issue147HomeNavigationTests
{
    // PIN page

    [Fact]
    public void CorrectPin_LeavesThePinPageBeforeOpeningTheTarget()
    {
        var source = Read("ViewModels", "PinEntryViewModel.cs");

        Assert.Single(Regex.Matches(source, @"_navigation\.GoToAsync\(_returnRoute\)"));
        Assert.Equal(2, Regex.Matches(source, @"await OpenReturnRouteAsync\(\);").Count);
        Assert.Contains("await _navigation.GoBackAsync();\n        await _navigation.GoToAsync(_returnRoute);", source.Replace("\r\n", "\n"), StringComparison.Ordinal);
    }

    // Returns to the start page

    [Fact]
    public void EndingTheCaregiverMode_GoesHomeThroughTheHomeNavigation()
    {
        var source = Read("ViewModels", "FlyoutViewModel.cs");

        Assert.Contains("await _homeNavigation.GoHomeAsync();", source, StringComparison.Ordinal);
        Assert.DoesNotContain("_navigation.GoToAsync(Routes.Main)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void LeavingAfterTheCaregiverAreaLocks_GoesHomeThroughTheHomeNavigation()
    {
        var source = Read("AppAccessCoordinator.cs");

        Assert.Contains("await home.GoHomeAsync();", source, StringComparison.Ordinal);
    }

    [Fact]
    public void SettingsPages_GetTheStartActionInTheirHeader()
    {
        var shell = Read("AppShell.xaml.cs");
        var header = Read("Services", "Home", "Maui", "SettingsHomeHeader.cs");

        Assert.Contains("SettingsHomeHeader.Attach(currentPage, home);", shell, StringComparison.Ordinal);
        Assert.Contains("SemanticProperties.SetDescription(start, AppResources.SettingsHomeButtonDescription);", header, StringComparison.Ordinal);
        Assert.Contains("_ = home.GoHomeAsync();", header, StringComparison.Ordinal);
        Assert.Equal("Zur Startseite", AppResources.SettingsHomeButtonDescription);
    }

    // Home intent

    [Fact]
    public void HomeIntent_IsHandledOncePerIntent()
    {
        var tracker = new HomeIntentTracker();
        var key = HomeIntentTracker.KeyOf(42, HomeRoute.MainAction);

        Assert.True(tracker.TryMarkHandled(key));
        Assert.False(tracker.TryMarkHandled(key));
        Assert.True(tracker.TryMarkHandled(HomeIntentTracker.KeyOf(43, HomeRoute.MainAction)));
    }

    [Fact]
    public void HandledHomeIntents_SurviveSavingAndRestoringTheActivityState()
    {
        var tracker = new HomeIntentTracker();
        var key = HomeIntentTracker.KeyOf(42, HomeRoute.MainAction);
        tracker.TryMarkHandled(key);

        var restored = new HomeIntentTracker();
        restored.Restore(tracker.Save());
        restored.Restore(null);

        Assert.False(restored.TryMarkHandled(key));
    }

    [Fact]
    public void AndroidHomeButton_IsForwardedOnCreateEvenWithASavedStateAndConsumedAfterwards()
    {
        var activity = Read("Platforms", "Android", "MainActivity.cs");

        var create = activity.IndexOf("protected override void OnCreate(", StringComparison.Ordinal);
        var resume = activity.IndexOf("protected override void OnResume(", StringComparison.Ordinal);
        var onCreate = activity[create..resume];
        var savedBranch = onCreate.IndexOf("if (savedInstanceState is null)", StringComparison.Ordinal);
        var forward = onCreate.IndexOf("ForwardHomeButton(Intent);", StringComparison.Ordinal);
        var branchEnd = onCreate.IndexOf("_homeIntents.Restore(", StringComparison.Ordinal);

        Assert.True(savedBranch >= 0 && branchEnd > savedBranch && forward > branchEnd, "OnCreate forwards the home intent after the saved-state branch.");
        Assert.Contains("_homeIntents.TryMarkHandled(", activity, StringComparison.Ordinal);
        Assert.Contains("intent.RemoveCategory(Intent.CategoryHome);", activity, StringComparison.Ordinal);
        Assert.Contains("outState.PutStringArray(HandledHomeIntentsKey, _homeIntents.Save());", activity, StringComparison.Ordinal);
    }

    // Pending home request

    [Fact]
    public async Task HomeRequest_BeforeTheShellIsShown_IsCarriedOutOnceTheShellIsShown()
    {
        var host = new FakeStackHost();
        var navigation = new FakeNavigation();
        var service = CreateService(host, navigation);

        await service.GoHomeAsync();
        Assert.Equal(0, host.PopAllCalls);

        host.Location = "//SettingsPage";
        await service.ApplyPendingHomeAsync();

        Assert.Equal(1, host.PopAllCalls);
        Assert.Equal([Routes.Main], navigation.Visited);

        host.Location = "//SettingsPage";
        await service.ApplyPendingHomeAsync();

        Assert.Equal(1, host.PopAllCalls);
    }

    [Fact]
    public async Task WithoutAPendingHomeRequest_ShowingTheShellChangesNothing()
    {
        var host = new FakeStackHost { Location = "//SettingsPage" };
        var navigation = new FakeNavigation();

        await CreateService(host, navigation).ApplyPendingHomeAsync();

        Assert.Equal(0, host.PopAllCalls);
        Assert.Empty(navigation.Visited);
    }

    [Fact]
    public void Shell_CarriesOutAPendingHomeRequestWhenItIsLoaded()
    {
        var shell = Read("AppShell.xaml.cs");

        Assert.Contains("Loaded += (_, _) => _ = home.ApplyPendingHomeAsync();", shell, StringComparison.Ordinal);
    }

    private static HomeNavigationService CreateService(FakeStackHost host, FakeNavigation navigation) =>
        new(host, navigation, new FakeUserLock(), NullLogger<HomeNavigationService>.Instance);

    private static string Read(params string[] parts) =>
        File.ReadAllText(Path.Combine([RepoRoot(), .. parts]));

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Erinnerfant.csproj")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private sealed class FakeStackHost : INavigationStackHost
    {
        public string? Location { get; set; }

        public int PopAllCalls { get; private set; }

        public string? CurrentLocation => Location;

        public Task DismissModalPagesAsync(Func<bool> mustKeep) => Task.CompletedTask;

        public Task PopAllToRootAsync()
        {
            PopAllCalls++;
            if (Location is not null && Location.StartsWith("//MainPage", StringComparison.Ordinal))
            {
                Location = "//MainPage";
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakeNavigation : INavigationService
    {
        public List<string> Visited { get; } = [];

        public Task GoToAsync(string route)
        {
            Visited.Add(route);
            return Task.CompletedTask;
        }

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task GoBackAsync() => Task.CompletedTask;
    }

    private sealed class FakeUserLock : IUserLockService
    {
        public bool IsLocked => false;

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
