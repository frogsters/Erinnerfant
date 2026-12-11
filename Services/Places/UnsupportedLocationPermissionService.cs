namespace Erinnerfant.Services.Places;

/// <summary>
/// <see cref="ILocationPermissionService"/> for platforms without background location tracking; grants nothing.
/// </summary>
public sealed class UnsupportedLocationPermissionService : ILocationPermissionService
{
    /// <inheritdoc />
    public bool HasBluetoothAccess => false;

    /// <inheritdoc />
    public LocationPermissionState GetState() => LocationPermissionState.Denied;

    /// <inheritdoc />
    public Task<LocationPermissionState> RequestForegroundAsync() => Task.FromResult(LocationPermissionState.Denied);

    /// <inheritdoc />
    public Task<LocationPermissionState> RequestBackgroundAsync() => Task.FromResult(LocationPermissionState.Denied);

    /// <inheritdoc />
    public Task<bool> RequestBluetoothAsync() => Task.FromResult(false);
}
