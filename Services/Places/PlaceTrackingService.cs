using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Default <see cref="IPlaceTrackingService"/>. All work is serialized, because positions, Bluetooth
/// events and synchronizations arrive on different threads.
/// </summary>
/// <remarks>
/// The tracking only runs while the feature <see cref="FeatureNames.Places"/> is enabled, the admin has
/// switched it on and "Immer zulassen" is granted. Nothing here creates events.
/// </remarks>
public sealed class PlaceTrackingService : IPlaceTrackingService, IDisposable
{
    private static readonly TimeSpan PurgeCheckInterval = TimeSpan.FromHours(1);

    private readonly ILocationTrackingPlatformService _platform;
    private readonly ILocationPermissionService _permissions;
    private readonly IBluetoothVehicleMonitor _bluetooth;
    private readonly IPlaceTrackingSettingsStore _settings;
    private readonly ILocationHistoryRepository _history;
    private readonly IPlaceRepository _places;
    private readonly IPlaceLearningService _learning;
    private readonly IDriveTripRecorder _trips;
    private readonly IRawDataRetentionService _retention;
    private readonly IFeatureFlagService _features;
    private readonly DrivingDetectionOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PlaceTrackingService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly List<LocationSample> _recentSamples = new();
    private MotionState _motion = MotionState.Unknown;
    private readonly List<string> _connectedDevices = new();
    private bool _openTripsClosed;
    private DateTime _nextPurgeCheckUtc = DateTime.MinValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceTrackingService"/> class.
    /// </summary>
    public PlaceTrackingService(
        ILocationTrackingPlatformService platform,
        ILocationPermissionService permissions,
        IBluetoothVehicleMonitor bluetooth,
        IPlaceTrackingSettingsStore settings,
        ILocationHistoryRepository history,
        IPlaceRepository places,
        IPlaceLearningService learning,
        IDriveTripRecorder trips,
        IRawDataRetentionService retention,
        IFeatureFlagService features,
        DrivingDetectionOptions options,
        TimeProvider timeProvider,
        ILogger<PlaceTrackingService> logger)
    {
        _platform = platform;
        _permissions = permissions;
        _bluetooth = bluetooth;
        _settings = settings;
        _history = history;
        _places = places;
        _learning = learning;
        _trips = trips;
        _retention = retention;
        _features = features;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;

        _platform.SampleReceived += OnSampleReceived;
        _bluetooth.ConnectionChanged += OnVehicleConnectionChanged;
        _features.FlagsChanged += OnFlagsChanged;
    }

    /// <inheritdoc />
    public event EventHandler<TrackingStatus>? StatusChanged;

    /// <inheritdoc />
    public TrackingStatus Status { get; private set; } = TrackingStatus.Off;

    /// <inheritdoc />
    public bool IsSupported => _platform.IsSupported;

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Gets the vehicle device that connected last and is still connected, or <c>null</c>.</summary>
    private string? ConnectedDevice => _connectedDevices.Count > 0 ? _connectedDevices[^1] : null;

    /// <summary>Gets the mode to run in: the current one, or moving right after a start for a quick first position.</summary>
    private TrackingMode ActiveMode => Status.Mode is TrackingMode.Off ? TrackingMode.Moving : Status.Mode;

    /// <inheritdoc />
    public Task<PlaceTrackingSettings> GetSettingsAsync() => _settings.GetAsync();

    /// <inheritdoc />
    public async Task SetTrackingEnabledAsync(bool enabled)
    {
        await _settings.UpdateAsync(s => s.IsTrackingEnabled = enabled);
        _logger.LogInformation("Location tracking switched {State}", enabled ? "on" : "off");
        await SyncTrackingAsync();
    }

    /// <inheritdoc />
    public async Task SetRetentionAsync(RawDataRetention retention)
    {
        if (!Enum.IsDefined(retention))
        {
            throw new ArgumentOutOfRangeException(nameof(retention), retention, "Unsupported retention.");
        }

        await _settings.UpdateAsync(s => s.Retention = retention);
        _logger.LogInformation("Raw trip retention set to {Months} months", (int)retention);
        await _retention.PurgeAsync();
    }

    /// <inheritdoc />
    public async Task SyncTrackingAsync()
    {
        try
        {
            await _features.InitializeAsync();
            await _retention.PurgeIfDueAsync();

            await _gate.WaitAsync();
            try
            {
                if (!_openTripsClosed)
                {
                    // Trips left open when the process ended; nothing can be running yet.
                    await _trips.CloseOpenTripsAsync(UtcNow);
                    _openTripsClosed = true;
                }

                var state = ResolveState(await _settings.GetAsync());
                if (state == TrackingState.Active)
                {
                    await StartAsync();
                }
                else
                {
                    await StopAsync();
                }

                SetStatus(new TrackingStatus(state, state == TrackingState.Active ? ActiveMode : TrackingMode.Off));
                await _learning.ProcessPendingStaysAsync();
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Synchronizing the location tracking failed");
        }
    }

    /// <inheritdoc />
    public async Task RecordSampleAsync(LocationSample sample)
    {
        ArgumentNullException.ThrowIfNull(sample);
        await _gate.WaitAsync();
        try
        {
            if (!Status.IsActive)
            {
                _logger.LogDebug("Position ignored: tracking is not active");
                return;
            }

            AddRecentSample(sample);
            _motion = MotionClassifier.Classify(_recentSamples, _options);
            var tripAction = await _trips.UpdateAsync(_motion, ConnectedDevice, sample.TimestampUtc);

            if (sample.Id == Guid.Empty)
            {
                sample.Id = Guid.NewGuid();
            }

            sample.TripId = _trips.CurrentTripId;
            await _history.AddSampleAsync(sample);

            var previousMode = Status.Mode;
            await ApplyModeAsync(AdaptiveTrackingPolicy.ResolveMode(_motion, _trips.CurrentTripId is not null, previousMode));
            if ((previousMode == TrackingMode.Standby && Status.Mode != TrackingMode.Standby) || tripAction == TripAction.End)
            {
                await _learning.ProcessPendingStaysAsync();
            }

            await PurgeIfDueAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _platform.SampleReceived -= OnSampleReceived;
        _bluetooth.ConnectionChanged -= OnVehicleConnectionChanged;
        _features.FlagsChanged -= OnFlagsChanged;
        _gate.Dispose();
    }

    private TrackingState ResolveState(PlaceTrackingSettings settings)
    {
        if (!_features.IsEnabled(FeatureNames.Places) || !settings.IsTrackingEnabled)
        {
            return TrackingState.Off;
        }

        if (!_platform.IsSupported)
        {
            return TrackingState.Unsupported;
        }

        return _permissions.GetState() == LocationPermissionState.Always ? TrackingState.Active : TrackingState.PermissionMissing;
    }

    private async Task StartAsync()
    {
        var interval = AdaptiveTrackingPolicy.GetInterval(ActiveMode)!;
        if (!_platform.IsRunning)
        {
            await _platform.StartAsync(interval);
            _logger.LogInformation("Location tracking started");
        }
        else if (Status.Mode is TrackingMode.Off)
        {
            // Restarted by the system: take over the running tracking with the current requests.
            await _platform.UpdateAsync(interval);
        }

        var deviceAddresses = (await _places.GetVehiclesAsync())
            .Select(v => v.BluetoothDeviceAddress)
            .OfType<string>()
            .Where(a => !string.IsNullOrEmpty(a))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (deviceAddresses.Count > 0 && _bluetooth.IsSupported && _permissions.HasBluetoothAccess)
        {
            _bluetooth.Start(deviceAddresses);
            _connectedDevices.RemoveAll(c => !deviceAddresses.Contains(c, StringComparer.OrdinalIgnoreCase));
        }
        else
        {
            _bluetooth.Stop();
            _connectedDevices.Clear();
        }
    }

    private async Task StopAsync()
    {
        _bluetooth.Stop();
        if (_platform.IsRunning)
        {
            await _platform.StopAsync();
            _logger.LogInformation("Location tracking stopped");
        }

        if (_trips.CurrentTripId is not null)
        {
            await _trips.CloseOpenTripsAsync(UtcNow);
        }

        _connectedDevices.Clear();
        _motion = MotionState.Unknown;
        _recentSamples.Clear();
    }

    private async Task ApplyModeAsync(TrackingMode mode)
    {
        if (mode == Status.Mode)
        {
            return;
        }

        await _platform.UpdateAsync(AdaptiveTrackingPolicy.GetInterval(mode)!);
        _logger.LogDebug("Tracking mode changed from {Previous} to {Mode}", Status.Mode, mode);
        SetStatus(Status with { Mode = mode });
    }

    private async Task OnVehicleConnectionChangedAsync(VehicleConnectionChangedEventArgs change)
    {
        await _gate.WaitAsync();
        try
        {
            _connectedDevices.RemoveAll(c => VehicleMatcher.IsSameDevice(c, change.DeviceAddress));
            if (change.IsConnected)
            {
                _connectedDevices.Add(change.DeviceAddress);
            }

            if (!Status.IsActive)
            {
                return;
            }

            _logger.LogInformation("Vehicle device {State}", change.IsConnected ? "connected" : "disconnected");
            var tripAction = await _trips.UpdateAsync(_motion, ConnectedDevice, UtcNow);
            await ApplyModeAsync(AdaptiveTrackingPolicy.ResolveMode(_motion, _trips.CurrentTripId is not null, Status.Mode));
            if (tripAction == TripAction.End)
            {
                await _learning.ProcessPendingStaysAsync();
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task PurgeIfDueAsync()
    {
        var now = UtcNow;
        if (now < _nextPurgeCheckUtc)
        {
            return;
        }

        _nextPurgeCheckUtc = now + PurgeCheckInterval;
        await _retention.PurgeIfDueAsync();
    }

    private void AddRecentSample(LocationSample sample)
    {
        _recentSamples.Add(sample);
        var keepFrom = sample.TimestampUtc - (_options.Window * 2);
        while (_recentSamples.Count > 2 && _recentSamples[0].TimestampUtc < keepFrom)
        {
            _recentSamples.RemoveAt(0);
        }
    }

    private void SetStatus(TrackingStatus status)
    {
        if (status == Status)
        {
            return;
        }

        Status = status;
        StatusChanged?.Invoke(this, status);
    }

    private async void OnSampleReceived(object? sender, LocationSample sample)
    {
        try
        {
            await RecordSampleAsync(sample);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Recording a position failed");
        }
    }

    private async void OnVehicleConnectionChanged(object? sender, VehicleConnectionChangedEventArgs e)
    {
        try
        {
            await OnVehicleConnectionChangedAsync(e);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Handling the vehicle connection failed");
        }
    }

    private async void OnFlagsChanged(object? sender, EventArgs e) => await SyncTrackingAsync();
}
