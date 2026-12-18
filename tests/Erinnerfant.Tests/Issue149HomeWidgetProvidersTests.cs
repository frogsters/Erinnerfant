using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.HomeWidgets.Providers;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Erinnerfant.Tests;

public sealed class Issue149HomeWidgetProvidersTests
{
    [Fact]
    public void MauiProgram_RegistersAddHomeWidgetsAndAllBuiltInProviders()
    {
        var mauiProgram = File.ReadAllText(Path.Combine(RepoRoot(), "MauiProgram.cs"));
        Assert.Contains("builder.Services.AddHomeWidgets();", mauiProgram, StringComparison.Ordinal);

        var registration = File.ReadAllText(Path.Combine(RepoRoot(), "Services", "HomeWidgets", "HomeWidgetRegistration.cs"));
        var expectedProviders = new[]
        {
            nameof(ContactsFavoritesWidgetProvider),
            nameof(PlacesMyPlacesWidgetProvider),
            nameof(ListsOpenWidgetProvider),
            nameof(AppointmentsUpcomingWidgetProvider),
            nameof(GalleriesRotatingPhotosWidgetProvider),
            nameof(AppsQuickLaunchWidgetProvider),
            nameof(GamesContinueWidgetProvider),
            nameof(ClockTimeDateWidgetProvider),
            nameof(ClockNextAlarmWidgetProvider),
            nameof(WeatherCurrentWidgetProvider),
            nameof(PhoneRecentCallsWidgetProvider),
            nameof(PhoneDialWidgetProvider),
            nameof(TasksOpenWidgetProvider),
            nameof(DiaryRecentWidgetProvider),
            nameof(AppointmentsNextWidgetProvider),
            nameof(ListsSingleWidgetProvider),
            nameof(GalleriesSingleWidgetProvider),
            nameof(GamesLaunchWidgetProvider),
            nameof(GamesOverviewWidgetProvider),
            nameof(NewsHeadlinesWidgetProvider),
            nameof(IconAppWidgetProvider),
        };

        foreach (var provider in expectedProviders)
        {
            Assert.Contains($"AddHomeWidget<{provider}>()", registration, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task IconAppWidgetProvider_CreatesKioskIconTileForAnyInternalApp()
    {
        var features = new AllEnabledFeatures();
        var nav = new RecordingNavigation();
        var provider = new IconAppWidgetProvider(features, nav, NullLogger<IconAppWidgetProvider>.Instance);

        Assert.True(provider.Descriptor.AllowMultiple);
        Assert.Equal(HomeWidgetSize.Small, provider.Descriptor.DefaultSize);

        var instance = new HomeWidgetInstance
        {
            TypeKey = HomeWidgetTypes.IconApp,
            Size = HomeWidgetSize.Small,
            ConfigJson = HomeWidgetConfigSerializer.Serialize(new IconWidgetConfig { TargetAppKey = "clock" })
        };

        Assert.Equal(HomeWidgetAvailability.Available, await provider.GetAvailabilityAsync(instance));

        var vm = Assert.IsType<HomeWidgetCardViewModel>(provider.CreateViewModel(instance));
        Assert.True(vm.IsIconStyle);
        Assert.Equal("Uhr & Wecker", vm.Title);

        await vm.OpenCommand.ExecuteAsync(null);
        Assert.Equal(Routes.Clock, nav.LastRoute);
    }

    [Fact]
    public async Task ClockTimeDateWidgetProvider_UpdatesPrimaryValueAndActivatesSafely()
    {
        var nav = new RecordingNavigation();
        var provider = new ClockTimeDateWidgetProvider(nav, TimeProvider.System, NullLogger<ClockTimeDateWidgetProvider>.Instance);
        var instance = new HomeWidgetInstance { TypeKey = HomeWidgetTypes.ClockTimeDate, Size = HomeWidgetSize.Small };

        var vm = Assert.IsType<HomeWidgetCardViewModel>(provider.CreateViewModel(instance));
        Assert.True(vm.IsLargeDisplay);
        Assert.False(string.IsNullOrWhiteSpace(vm.PrimaryValue));
        Assert.False(string.IsNullOrWhiteSpace(vm.Subtitle));

        vm.Activate();
        vm.Deactivate();

        await vm.OpenCommand.ExecuteAsync(null);
        Assert.Equal(Routes.Clock, nav.LastRoute);
    }

    [Fact]
    public void HomeWidgetHostXaml_FollowsXamlRules_NoFlexLayoutNoContentPresenterNoCombinedBindingContextAndIsVisible()
    {
        var hostPath = Path.Combine(RepoRoot(), "Controls", "HomeWidgetHost.xaml");
        var doc = XDocument.Load(hostPath);
        var elements = doc.Descendants().ToList();

        Assert.DoesNotContain(elements, e => e.Name.LocalName == "FlexLayout");
        Assert.DoesNotContain(elements, e => e.Name.LocalName == "ContentPresenter");
        Assert.DoesNotContain(elements, e =>
            e.Attribute("BindingContext") is not null && e.Attribute("IsVisible") is not null);
    }

    [Fact]
    public void HomeWidgetCardViewModel_MakesLargeCardsVisiblyTallerThanWideCards()
    {
        var wideCard = new HomeWidgetCardViewModel(
            new HomeWidgetInstance { TypeKey = HomeWidgetTypes.TasksOpen, Size = HomeWidgetSize.Wide },
            NullLogger.Instance);
        var largeCard = new HomeWidgetCardViewModel(
            new HomeWidgetInstance { TypeKey = HomeWidgetTypes.TasksOpen, Size = HomeWidgetSize.Large },
            NullLogger.Instance);

        Assert.False(wideCard.IsTall);
        Assert.True(largeCard.IsTall);
        Assert.True(largeCard.CardMinimumHeight > wideCard.CardMinimumHeight + 50);
    }

    [Fact]
    public void ClassicAndItemCountProviders_DoNotOfferDuplicateLargeSize()
    {
        var features = new AllEnabledFeatures();
        var classicProviders = new IHomeWidgetProvider[]
        {
            new ContactsFavoritesWidgetProvider(features, NullLogger<ContactsFavoritesWidgetProvider>.Instance),
            new PlacesMyPlacesWidgetProvider(features, NullLogger<PlacesMyPlacesWidgetProvider>.Instance),
            new ListsOpenWidgetProvider(features, NullLogger<ListsOpenWidgetProvider>.Instance),
            new AppointmentsUpcomingWidgetProvider(features, NullLogger<AppointmentsUpcomingWidgetProvider>.Instance),
            new GalleriesRotatingPhotosWidgetProvider(features, NullLogger<GalleriesRotatingPhotosWidgetProvider>.Instance),
            new AppsQuickLaunchWidgetProvider(features, NullLogger<AppsQuickLaunchWidgetProvider>.Instance),
            new GamesContinueWidgetProvider(features, NullLogger<GamesContinueWidgetProvider>.Instance),
        };

        foreach (var provider in classicProviders)
        {
            Assert.Single(provider.Descriptor.AllowedSizes);
            Assert.Equal(HomeWidgetSize.Wide, provider.Descriptor.AllowedSizes[0]);
            Assert.Equal(HomeWidgetSize.Wide, provider.Descriptor.DefaultSize);
        }
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erinnerfant.csproj")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Erinnerfant.csproj not found");
    }

    private sealed class AllEnabledFeatures : IFeatureFlagService
    {
        public event EventHandler? FlagsChanged;
        public bool IsEnabled(string featureName) => true;
        public bool IsPackageEnabled(string packageId) => true;
        public IReadOnlyList<FeaturePackageState> GetPackages() => Array.Empty<FeaturePackageState>();
        public Task InitializeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SetFeatureEnabledAsync(string featureName, bool enabled)
        {
            FlagsChanged?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }
        public Task SetPackageEnabledAsync(string packageId, bool enabled) => Task.CompletedTask;
    }

    private sealed class RecordingNavigation : INavigationService
    {
        public string? LastRoute { get; private set; }
        public Task GoToAsync(string route)
        {
            LastRoute = route;
            return Task.CompletedTask;
        }

        public Task GoToAsync(string route, IDictionary<string, object> parameters) => GoToAsync(route);
        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) => GoToAsync(route);
        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => GoToAsync(route);
        public Task GoBackAsync() => Task.CompletedTask;
        public Task OpenModalAsync(string route) => GoToAsync(route);
        public Task CloseModalAsync() => Task.CompletedTask;
    }
}
