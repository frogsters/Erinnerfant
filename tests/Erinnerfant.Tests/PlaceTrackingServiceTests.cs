using Erinnerfant.Models;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class PlaceTrackingServiceTests : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(Start));
    private readonly FakeLocationTrackingPlatformService _platform = new();
    private readonly FakeLocationPermissionService _permissions = new();
    private readonly FakeBluetoothVehicleMonitor _bluetooth = new();
    private readonly FeatureFlagService _features;
    private PlaceTrackingService _service = null!;
    private readonly List<TrackingStatus> _statusChanges = new();

    public PlaceTrackingServiceTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
    }

    /// <summary>Seeds the flags before the service subscribes, so no flag-triggered sync races the test.</summary>
    public async Task InitializeAsync()
    {
        await _features.InitializeAsync();
        var learning = new PlaceLearningService(
            _db.History, _db.Places, _db.TrackingSettings, new FakePlaceGeocoder(), new PlaceDetectionOptions(), _time,
            NullLogger<PlaceLearningService>.Instance);
        var trips = new DriveTripRecorder(_db.History, _db.Places, new DrivingDetectionOptions(), NullLogger<DriveTripRecorder>.Instance);
        var retention = new RawDataRetentionService(_db.History, _db.TrackingSettings, _time, NullLogger<RawDataRetentionService>.Instance);
        _service = new PlaceTrackingService(
            _platform, _permissions, _bluetooth, _db.TrackingSettings, _db.History, _db.Places, learning, trips, retention, _features,
            new DrivingDetectionOptions(), _time, NullLogger<PlaceTrackingService>.Instance);
        _service.StatusChanged += (_, status) => _statusChanges.Add(status);
    }

    public async Task DisposeAsync()
    {
        _service.Dispose();
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task NewInstallation_TrackingIsOffAndNothingRuns()
    {
        await _service.SyncTrackingAsync();

        Assert.Equal(TrackingState.Off, _service.Status.State);
        Assert.False(_platform.IsRunning);
        Assert.Equal(0, _platform.StartCount);
    }

    [Fact]
    public async Task SwitchingOn_WithAlwaysPermission_StartsInMovingModeAndReportsActive()
    {
        await _service.SetTrackingEnabledAsync(true);

        Assert.True(_service.Status.IsActive);
        Assert.Equal(TrackingMode.Moving, _service.Status.Mode);
        Assert.True(_platform.IsRunning);
        Assert.Equal(AdaptiveTrackingPolicy.Moving, Assert.Single(_platform.Requests));
        Assert.Contains(_statusChanges, s => s.IsActive);
        Assert.True((await _service.GetSettingsAsync()).IsTrackingEnabled);
    }

    [Theory]
    [InlineData(LocationPermissionState.Denied)]
    [InlineData(LocationPermissionState.WhileInUse)]
    public async Task SwitchingOn_WithoutAlwaysPermission_DoesNotTrack(LocationPermissionState permission)
    {
        _permissions.State = permission;

        await _service.SetTrackingEnabledAsync(true);

        Assert.Equal(TrackingState.PermissionMissing, _service.Status.State);
        Assert.False(_platform.IsRunning);
    }

    [Fact]
    public async Task UnsupportedPlatform_ReportsUnsupported()
    {
        _platform.IsSupported = false;

        await _service.SetTrackingEnabledAsync(true);

        Assert.Equal(TrackingState.Unsupported, _service.Status.State);
        Assert.False(_service.IsSupported);
        Assert.Equal(0, _platform.StartCount);
    }

    [Fact]
    public async Task SwitchingOff_StopsTrackingBluetoothAndTheRunningTrip()
    {
        await AddVehicleAsync("00:11:22:33:44:55");
        await _service.SetTrackingEnabledAsync(true);
        _bluetooth.Raise(isConnected: true);
        await WaitUntilAsync(async () => (await _db.History.GetOpenTripsAsync()).Count == 1);

        await _service.SetTrackingEnabledAsync(false);

        Assert.Equal(TrackingState.Off, _service.Status.State);
        Assert.Equal(TrackingMode.Off, _service.Status.Mode);
        Assert.False(_platform.IsRunning);
        Assert.Null(_bluetooth.WatchedAddress);
        Assert.Empty(await _db.History.GetOpenTripsAsync());
    }

    [Fact]
    public async Task DisablingThePlacesFeature_StopsTracking()
    {
        await _service.SetTrackingEnabledAsync(true);

        await _features.SetFeatureEnabledAsync(FeatureNames.Places, false);
        await WaitUntilAsync(() => Task.FromResult(!_platform.IsRunning));

        Assert.Equal(TrackingState.Off, _service.Status.State);
    }

    [Fact]
    public async Task StandingStill_SwitchesToStandbyWithMinimalRequests()
    {
        await _service.SetTrackingEnabledAsync(true);

        foreach (var sample in GeoTestData.Stay(Start, TimeSpan.FromMinutes(4), GeoTestData.At(0), TimeSpan.FromMinutes(1)))
        {
            await _service.RecordSampleAsync(sample);
        }

        Assert.Equal(TrackingMode.Standby, _service.Status.Mode);
        Assert.Equal(AdaptiveTrackingPolicy.Standby, _platform.Requests[^1]);
        Assert.Equal(5, (await _db.History.GetSamplesAsync(DateTime.MinValue, 100)).Count);
    }

    [Fact]
    public async Task Driving_RecordsARawTripAndSwitchesToDrivingMode()
    {
        await _service.SetTrackingEnabledAsync(true);

        for (var i = 0; i < 6; i++)
        {
            await _service.RecordSampleAsync(GeoTestData.Sample(Start.AddSeconds(i * 15), GeoTestData.At(i * 210)));
        }

        Assert.Equal(TrackingMode.Driving, _service.Status.Mode);
        Assert.Equal(AdaptiveTrackingPolicy.Driving, _platform.Requests[^1]);
        var trip = Assert.Single(await _db.History.GetOpenTripsAsync());
        Assert.Equal(DriveTripTrigger.Motion, trip.Trigger);
        Assert.NotEmpty(await _db.History.GetTripSamplesAsync(trip.Id));
    }

    [Fact]
    public async Task VehicleBluetooth_StartsAndEndsATripCountedForTheVehiclePlace()
    {
        var vehicle = await AddVehicleAsync("00:11:22:33:44:55");
        await _service.SetTrackingEnabledAsync(true);
        Assert.Equal("00:11:22:33:44:55", _bluetooth.WatchedAddress);

        _bluetooth.Raise(isConnected: true);
        await WaitUntilAsync(() => Task.FromResult(_service.Status.Mode == TrackingMode.Driving));
        var trip = Assert.Single(await _db.History.GetOpenTripsAsync());
        Assert.Equal(DriveTripTrigger.Bluetooth, trip.Trigger);

        _time.Now = _time.Now.AddMinutes(20);
        _bluetooth.Raise(isConnected: false);
        await WaitUntilAsync(() => Task.FromResult(_service.Status.Mode != TrackingMode.Driving));

        Assert.Empty(await _db.History.GetOpenTripsAsync());
        Assert.Equal(1, (await _db.Places.GetPlaceAsync(vehicle.Id))?.VisitCount);
    }

    [Fact]
    public async Task Bluetooth_WatchesTheDevicesOfAllVehicles()
    {
        await AddVehicleAsync("00:11:22:33:44:55", "Golf");
        await AddVehicleAsync("AA:BB:CC:DD:EE:FF", "Auto von Anna");
        await AddVehicleAsync(null, "Moped");

        await _service.SetTrackingEnabledAsync(true);

        Assert.Equivalent(new[] { "00:11:22:33:44:55", "AA:BB:CC:DD:EE:FF" }, _bluetooth.WatchedAddresses);
    }

    [Fact]
    public async Task VehicleBluetooth_AttributesEachTripToTheVehicleThatConnected()
    {
        var golf = await AddVehicleAsync("00:11:22:33:44:55", "Golf");
        var polo = await AddVehicleAsync("AA:BB:CC:DD:EE:FF", "Auto von Anna");
        await _service.SetTrackingEnabledAsync(true);

        _bluetooth.Raise("aa:bb:cc:dd:ee:ff", isConnected: true);
        await WaitUntilAsync(() => Task.FromResult(_service.Status.Mode == TrackingMode.Driving));
        Assert.Equal(polo.Id, Assert.Single(await _db.History.GetOpenTripsAsync()).VehiclePlaceId);

        _time.Now = _time.Now.AddMinutes(20);
        _bluetooth.Raise("AA:BB:CC:DD:EE:FF", isConnected: false);
        await WaitUntilAsync(() => Task.FromResult(_service.Status.Mode != TrackingMode.Driving));
        Assert.Empty(await _db.History.GetOpenTripsAsync());

        _time.Now = _time.Now.AddHours(2);
        _bluetooth.Raise("00:11:22:33:44:55", isConnected: true);
        await WaitUntilAsync(() => Task.FromResult(_service.Status.Mode == TrackingMode.Driving));
        Assert.Equal(golf.Id, Assert.Single(await _db.History.GetOpenTripsAsync()).VehiclePlaceId);

        _time.Now = _time.Now.AddMinutes(10);
        _bluetooth.Raise("00:11:22:33:44:55", isConnected: false);
        await WaitUntilAsync(() => Task.FromResult(_service.Status.Mode != TrackingMode.Driving));

        Assert.Equal(1, (await _db.Places.GetPlaceAsync(golf.Id))?.VisitCount);
        Assert.Equal(1, (await _db.Places.GetPlaceAsync(polo.Id))?.VisitCount);
    }

    [Fact]
    public async Task TheTrip_EndsOnlyWhenNoVehicleDeviceIsConnectedAnymore()
    {
        await AddVehicleAsync("00:11:22:33:44:55", "Golf");
        await AddVehicleAsync("AA:BB:CC:DD:EE:FF", "Auto von Anna");
        await _service.SetTrackingEnabledAsync(true);

        _bluetooth.Raise("00:11:22:33:44:55", isConnected: true);
        await WaitUntilAsync(() => Task.FromResult(_service.Status.Mode == TrackingMode.Driving));
        _bluetooth.Raise("AA:BB:CC:DD:EE:FF", isConnected: true);
        _bluetooth.Raise("00:11:22:33:44:55", isConnected: false);
        await Task.Delay(100);
        Assert.Single(await _db.History.GetOpenTripsAsync());

        _bluetooth.Raise("AA:BB:CC:DD:EE:FF", isConnected: false);
        await WaitUntilAsync(async () => (await _db.History.GetOpenTripsAsync()).Count == 0);
    }

    [Fact]
    public async Task Bluetooth_IsNotWatchedWithoutAccessOrDevice()
    {
        await AddVehicleAsync("00:11:22:33:44:55");
        _permissions.HasBluetoothAccess = false;
        await _service.SetTrackingEnabledAsync(true);
        Assert.Empty(_bluetooth.WatchedAddresses);

        _permissions.HasBluetoothAccess = true;
        var vehicle = Assert.Single(await _db.Places.GetVehiclesAsync());
        vehicle.BluetoothDeviceAddress = null;
        await _db.Places.SavePlaceAsync(vehicle);
        await _service.SyncTrackingAsync();
        Assert.Empty(_bluetooth.WatchedAddresses);
    }

    [Fact]
    public async Task LeavingAfterAStay_RecordsTheStayWithoutCreatingEvents()
    {
        await _service.SetTrackingEnabledAsync(true);
        foreach (var sample in GeoTestData.Stay(Start, TimeSpan.FromMinutes(15), GeoTestData.At(0), TimeSpan.FromMinutes(1)))
        {
            await _service.RecordSampleAsync(sample);
        }

        Assert.Equal(TrackingMode.Standby, _service.Status.Mode);
        await _service.RecordSampleAsync(GeoTestData.Sample(Start.AddMinutes(17), GeoTestData.At(300), speed: 1.3));

        Assert.Equal(TrackingMode.Moving, _service.Status.Mode);
        Assert.Equal(1, Assert.Single(await _db.Places.GetClustersAsync()).VisitCount);
        Assert.Empty(await _db.Database.GetEventsForDateAsync(Start.Date));
    }

    [Fact]
    public async Task PlatformSamples_AreRecordedThroughTheEvent()
    {
        await _service.SetTrackingEnabledAsync(true);

        _platform.Raise(GeoTestData.Sample(Start, GeoTestData.At(0)));
        await WaitUntilAsync(async () => (await _db.History.GetSamplesAsync(DateTime.MinValue, 10)).Count == 1);
    }

    [Fact]
    public async Task Samples_AreIgnoredWhileNotActive()
    {
        await _service.RecordSampleAsync(GeoTestData.Sample(Start, GeoTestData.At(0)));

        Assert.Empty(await _db.History.GetSamplesAsync(DateTime.MinValue, 10));
    }

    [Fact]
    public async Task SystemRestartedTracking_IsTakenOverWithoutASecondStart()
    {
        _platform.IsRunning = true;
        await _db.TrackingSettings.UpdateAsync(s => s.IsTrackingEnabled = true);

        await _service.SyncTrackingAsync();

        Assert.True(_service.Status.IsActive);
        Assert.Equal(0, _platform.StartCount);
        Assert.Equal(AdaptiveTrackingPolicy.Moving, Assert.Single(_platform.Requests));
    }

    [Fact]
    public async Task Sync_ClosesTripsLeftOpenByAnEarlierRun()
    {
        await _db.History.SaveTripAsync(new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = Start.AddHours(-1) });

        await _service.SyncTrackingAsync();

        Assert.Empty(await _db.History.GetOpenTripsAsync());
    }

    [Fact]
    public async Task SetRetention_StoresItAndPurgesExpiredTrips()
    {
        await _db.History.SaveTripAsync(new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = Start.AddMonths(-18), EndedAtUtc = Start.AddMonths(-18).AddHours(1) });

        await _service.SetRetentionAsync(RawDataRetention.TwelveMonths);

        Assert.Equal(RawDataRetention.TwelveMonths, (await _service.GetSettingsAsync()).Retention);
        Assert.Empty(await _db.History.GetTripsAsync());
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _service.SetRetentionAsync((RawDataRetention)6));
    }

    private async Task<Place> AddVehicleAsync(string? bluetoothAddress, string name = "Auto")
    {
        var vehicle = new Place
        {
            Id = Guid.NewGuid(),
            Name = name,
            Source = PlaceSource.Vehicle,
            BluetoothDeviceAddress = bluetoothAddress,
            CreatedAtUtc = Start
        };
        await _db.Places.SavePlaceAsync(vehicle);
        return vehicle;
    }

    /// <summary>Waits for work started by fire-and-forget event handlers.</summary>
    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(10);
        }

        Assert.Fail("Condition not met in time.");
    }
}
