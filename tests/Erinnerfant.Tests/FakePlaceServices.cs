using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

internal sealed class FakePlaceGeocoder : IPlaceGeocoder
{
    public GeocodedAddress? Address { get; set; }

    public GeoCoordinate? Coordinate { get; set; }

    public bool Throws { get; set; }

    public int ReverseCalls { get; private set; }

    public Task<GeocodedAddress?> ReverseGeocodeAsync(GeoCoordinate position, CancellationToken cancellationToken = default)
    {
        ReverseCalls++;
        return Throws ? throw new InvalidOperationException("Geocoder offline") : Task.FromResult(Address);
    }

    public Task<GeoCoordinate?> GeocodeAddressAsync(string address, CancellationToken cancellationToken = default) =>
        Task.FromResult(Coordinate);
}

internal sealed class FakeLocationTrackingPlatformService : ILocationTrackingPlatformService
{
    public bool IsSupported { get; set; } = true;

    public bool IsRunning { get; set; }

    public List<TrackingInterval> Requests { get; } = new();

    public int StartCount { get; private set; }

    public int StopCount { get; private set; }

    public event EventHandler<Erinnerfant.Models.LocationSample>? SampleReceived;

    public void Raise(Erinnerfant.Models.LocationSample sample) => SampleReceived?.Invoke(this, sample);

    public Task StartAsync(TrackingInterval interval)
    {
        StartCount++;
        IsRunning = true;
        Requests.Add(interval);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(TrackingInterval interval)
    {
        Requests.Add(interval);
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        StopCount++;
        IsRunning = false;
        return Task.CompletedTask;
    }
}

internal sealed class FakeLocationPermissionService : ILocationPermissionService
{
    public LocationPermissionState State { get; set; } = LocationPermissionState.Always;

    public LocationPermissionState ForegroundResult { get; set; } = LocationPermissionState.WhileInUse;

    public LocationPermissionState BackgroundResult { get; set; } = LocationPermissionState.Always;

    public bool HasBluetoothAccess { get; set; } = true;

    public int BackgroundRequests { get; private set; }

    public LocationPermissionState GetState() => State;

    public Task<LocationPermissionState> RequestForegroundAsync()
    {
        State = ForegroundResult;
        return Task.FromResult(State);
    }

    public Task<LocationPermissionState> RequestBackgroundAsync()
    {
        BackgroundRequests++;
        State = BackgroundResult;
        return Task.FromResult(State);
    }

    public Task<bool> RequestBluetoothAsync() => Task.FromResult(HasBluetoothAccess);
}

internal sealed class FakeBluetoothVehicleMonitor : IBluetoothVehicleMonitor
{
    public bool IsSupported { get; set; } = true;

    public IReadOnlyList<string> WatchedAddresses { get; private set; } = [];

    public string? WatchedAddress => WatchedAddresses.FirstOrDefault();

    public List<BluetoothDeviceInfo> PairedDevices { get; } = new();

    public event EventHandler<VehicleConnectionChangedEventArgs>? ConnectionChanged;

    public void Raise(bool isConnected) => Raise(WatchedAddress ?? string.Empty, isConnected);

    public void Raise(string deviceAddress, bool isConnected) =>
        ConnectionChanged?.Invoke(this, new VehicleConnectionChangedEventArgs(deviceAddress, isConnected));

    public Task<IReadOnlyList<BluetoothDeviceInfo>> GetPairedDevicesAsync() => Task.FromResult<IReadOnlyList<BluetoothDeviceInfo>>(PairedDevices);

    public void Start(IReadOnlyCollection<string> deviceAddresses) => WatchedAddresses = deviceAddresses.ToList();

    public void Stop() => WatchedAddresses = [];
}

internal sealed class FakePlaceTrackingService : IPlaceTrackingService
{
    private readonly Erinnerfant.Models.PlaceTrackingSettings _settings = new();

    public TrackingStatus Status { get; set; } = TrackingStatus.Off;

    public bool IsSupported { get; set; } = true;

    public int SyncCount { get; private set; }

    public event EventHandler<TrackingStatus>? StatusChanged;

    public void RaiseStatus(TrackingStatus status)
    {
        Status = status;
        StatusChanged?.Invoke(this, status);
    }

    public Task<Erinnerfant.Models.PlaceTrackingSettings> GetSettingsAsync() => Task.FromResult(_settings);

    public Task SetTrackingEnabledAsync(bool enabled)
    {
        _settings.IsTrackingEnabled = enabled;
        RaiseStatus(enabled ? new TrackingStatus(TrackingState.Active, TrackingMode.Moving) : TrackingStatus.Off);
        return Task.CompletedTask;
    }

    public Task SetRetentionAsync(Erinnerfant.Models.RawDataRetention retention)
    {
        _settings.Retention = retention;
        return Task.CompletedTask;
    }

    public Task SyncTrackingAsync()
    {
        SyncCount++;
        return Task.CompletedTask;
    }

    public Task RecordSampleAsync(Erinnerfant.Models.LocationSample sample) => Task.CompletedTask;
}
