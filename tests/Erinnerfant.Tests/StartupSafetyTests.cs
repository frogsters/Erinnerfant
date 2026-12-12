using System.Text.RegularExpressions;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards issue #16: everything resolved while the <c>App</c> constructor runs must not create pages or
/// controls, because <c>Styles.xaml</c> is only loaded by <c>App.InitializeComponent()</c>.
/// </summary>
public partial class StartupSafetyTests
{
    /// <summary>The theme service and every implementation it depends on at startup.</summary>
    public static TheoryData<string> ThemeStartupServices => new()
    {
        "ThemeService",
        "ToolkitSystemBarService",
        "AndroidDynamicColorProvider",
        "AndroidSystemAccessibilityService",
        "AndroidSystemBarService"
    };

    /// <summary>The location tracking, resolved by the access coordinator, and the implementations it depends on.</summary>
    public static TheoryData<string> PlaceTrackingStartupServices => new()
    {
        "PlaceTrackingService",
        "PlaceLearningService",
        "DriveTripRecorder",
        "RawDataRetentionService",
        "MauiPlaceGeocoder",
        "AndroidLocationTrackingPlatformService",
        "AndroidLocationPermissionService",
        "AndroidBluetoothVehicleMonitor"
    };

    /// <summary>
    /// The call log service, resolved by the access coordinator, with the contact tracking it now depends on,
    /// and the other contact services with their platform implementations.
    /// </summary>
    public static TheoryData<string> ContactStartupServices => new()
    {
        "CallLogService",
        "ContactCallTracker",
        "ContactRepository",
        "ContactSyncService",
        "ContactService",
        "ContactReminderService",
        "AndroidDeviceContactReader",
        "AndroidContactPermissionService"
    };

    /// <summary>The periodic worker for proactive hints (#22) with its producer and its platform scheduler.</summary>
    public static TheoryData<string> ProactiveWorkerServices => new()
    {
        "ProactiveWorkerService",
        "ContactReminderCardProducer",
        "AndroidProactiveWorkerScheduler"
    };

    /// <summary>The help button services, created with the start page, and their platform implementations.</summary>
    public static TheoryData<string> EmergencyServices => new()
    {
        "EmergencyAlertDispatcher",
        "EmergencyHelpService",
        "HttpEmergencyPushClient",
        "MauiEmergencyLocationProvider",
        "MauiEmergencyDialer",
        "AndroidEmergencyLocationProvider",
        "AndroidEmergencyDialer"
    };

    [Fact]
    public void App_OnlyDependsOnTheAccessCoordinatorAndTheThemeService()
    {
        var parameters = ConstructorParameterTypes("App.xaml.cs", "App");

        Assert.Equal(new[] { "AppAccessCoordinator", "IThemeService" }, parameters);
    }

    [Theory]
    [MemberData(nameof(ThemeStartupServices))]
    public void ThemeStartupServices_OnlyDependOnInterfaces(string type)
    {
        var parameters = ConstructorParameterTypes($"{type}.cs", type);

        Assert.All(parameters, parameter => Assert.Matches(InterfaceName(), parameter));
    }

    [Theory]
    [MemberData(nameof(PlaceTrackingStartupServices))]
    public void PlaceTrackingStartupServices_OnlyDependOnInterfacesOptionsAndTheClock(string type)
    {
        var parameters = ConstructorParameterTypes($"{type}.cs", type);

        Assert.All(parameters, parameter => Assert.Matches(NonUiDependency(), parameter));
    }

    [Theory]
    [MemberData(nameof(ContactStartupServices))]
    public void ContactStartupServices_OnlyDependOnInterfacesOptionsAndTheClock(string type)
    {
        var parameters = ConstructorParameterTypes($"{type}.cs", type);

        Assert.All(parameters, parameter => Assert.Matches(NonUiDependency(), parameter));
    }

    [Theory]
    [MemberData(nameof(ProactiveWorkerServices))]
    public void ProactiveWorkerServices_OnlyDependOnInterfacesOptionsAndTheClock(string type)
    {
        var parameters = ConstructorParameterTypes($"{type}.cs", type);

        Assert.All(parameters, parameter => Assert.Matches(NonUiDependency(), parameter));
    }

    [Fact]
    public void AccessCoordinator_OnlyGetsTheSchedulerOfTheProactiveWorker()
    {
        var parameters = ConstructorParameterTypes("AppAccessCoordinator.cs", "AppAccessCoordinator");

        Assert.Contains("IProactiveWorkerScheduler", parameters);
        Assert.DoesNotContain("IProactiveWorkerService", parameters);
        Assert.DoesNotContain("ICardService", parameters);
    }

    [Fact]
    public void ProactiveWorker_IsRegisteredOnceWithItsSchedulerForAndroidAndOtherPlatforms()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Single(Regex.Matches(program, @"AddSingleton<IProactiveWorkerService, ProactiveWorkerService>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IProactiveCardProducer, ContactReminderCardProducer>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IProactiveDeliveryRepository, ProactiveDeliveryRepository>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton\(new ProactiveWorkerOptions\(\)\)"));
        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IProactiveWorkerScheduler,").Count);
        Assert.DoesNotContain("ContactReminderCardPublisher", program, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(EmergencyServices))]
    public void EmergencyServices_OnlyDependOnInterfacesOptionsAndTheClock(string type)
    {
        var parameters = ConstructorParameterTypes($"{type}.cs", type);

        Assert.All(parameters, parameter => Assert.Matches(NonUiOrHttpDependency(), parameter));
    }

    [Fact]
    public void EmergencyServices_AreRegisteredOnceAndPlatformServicesForAndroidAndOtherPlatforms()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IEmergencyLocationProvider,").Count);
        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IEmergencyDialer,").Count);
        Assert.Single(Regex.Matches(program, @"AddSingleton<IEmergencyPushClient>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IEmergencyAlertRepository, EmergencyAlertRepository>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IEmergencySettingsStore, EmergencySettingsStore>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IEmergencyAlertDispatcher, EmergencyAlertDispatcher>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IEmergencyHelpService, EmergencyHelpService>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton\(new EmergencyOptions\(\)\)"));
    }

    [Fact]
    public void ContactServices_AreRegisteredOnceAndPlatformServicesForAndroidAndOtherPlatforms()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IDeviceContactReader,").Count);
        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IContactPermissionService,").Count);
        Assert.Single(Regex.Matches(program, @"AddSingleton<IContactRepository, ContactRepository>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IContactCallTracker, ContactCallTracker>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IContactSyncService, ContactSyncService>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IContactService, ContactService>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<IContactReminderService, ContactReminderService>"));
    }

    [Fact]
    public void DataPool_IsRegisteredOnceWithAllItsSourcesAndOnlyCreatedForTheStartPage()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Single(Regex.Matches(program, @"AddSingleton<IDataPoolService, DataPoolService>"));
        foreach (var source in new[] { "EventDataPoolSource", "AppointmentDataPoolSource", "PlaceDataPoolSource", "CallDataPoolSource" })
        {
            Assert.Single(Regex.Matches(program, $@"AddSingleton<IDataPoolSource, {source}>"));
        }

        Assert.Single(Regex.Matches(program, @"AddTransient<DiaryTimelineViewModel>"));
    }

    [Fact]
    public void PlaceTrackingPlatformServices_AreRegisteredForAndroidAndOtherPlatforms()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<ILocationTrackingPlatformService,").Count);
        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<ILocationPermissionService,").Count);
        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IBluetoothVehicleMonitor,").Count);
        Assert.Single(Regex.Matches(program, @"AddSingleton<IPlaceTrackingService, PlaceTrackingService>"));
    }

    [Fact]
    public void ThemeServiceDependencies_AreRegisteredForAndroidAndOtherPlatforms()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));
        var services = ConstructorParameterTypes("ThemeService.cs", "ThemeService").Where(p => !p.StartsWith("ILogger", StringComparison.Ordinal));

        foreach (var service in services)
        {
            var registrations = Regex.Matches(program, $@"AddSingleton<{service},").Count;
            Assert.True(registrations is 1 or 2, $"{service} is registered {registrations} times.");
        }

        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IDynamicColorProvider,").Count);
        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<ISystemAccessibilityService,").Count);
        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<ISystemBarService,").Count);
    }

    [Theory]
    [InlineData("KioskStatusService")]
    [InlineData("AndroidKioskStatusProvider")]
    public void KioskStatusServices_OnlyDependOnInterfacesAndTheClock(string type)
    {
        var source = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", $"{type}.cs"));
        var parameters = Regex.IsMatch(source, $@"public {type}\(") ? ConstructorParameterTypes($"{type}.cs", type) : [];

        Assert.All(parameters, parameter => Assert.Matches(NonUiDependency(), parameter));
    }

    [Fact]
    public void KioskStatusBar_IsRegisteredForAndroidAndOtherPlatformsAndNotResolvedByTheApp()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));
        var app = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "App.xaml.cs"));
        var activity = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MainActivity.cs"));

        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IKioskStatusProvider,").Count);
        Assert.Single(Regex.Matches(program, @"AddSingleton<IKioskStatusService, KioskStatusService>"));
        Assert.Single(Regex.Matches(program, @"AddSingleton<Platforms\.Android\.Services\.AndroidKioskStatusBar>"));
        Assert.DoesNotContain("KioskStatus", app, StringComparison.Ordinal);
        Assert.Contains("AndroidKioskStatusBar>()?.Attach(this)", activity, StringComparison.Ordinal);
    }

    private static string[] ConstructorParameterTypes(string file, string type)
    {
        var source = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", file));
        var match = Regex.Match(source, $@"public {type}\((?<parameters>[^)]*)\)");
        Assert.True(match.Success, $"No public constructor found in {file}.");

        return match.Groups["parameters"].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(parameter => parameter[..parameter.LastIndexOf(' ')].Trim())
            .ToArray();
    }

    [GeneratedRegex(@"^I[A-Z]\w*(<\w+>)?$")]
    private static partial Regex InterfaceName();

    [GeneratedRegex(@"^(I[A-Z]\w*(<\w+>)?|TimeProvider|\w+Options)$")]
    private static partial Regex NonUiDependency();

    [GeneratedRegex(@"^(I[A-Z]\w*(<\w+>)?|TimeProvider|\w+Options|HttpClient)$")]
    private static partial Regex NonUiOrHttpDependency();
}
