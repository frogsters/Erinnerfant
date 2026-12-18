using System.Runtime.Versioning;
using Android;
using Android.Content.PM;
using AndroidX.Core.Content;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Places;

/// <summary>
/// Requests the location permissions in the order Android 11+ requires: precise location while in use
/// first, then background location, which the system grants on its own settings page.
/// </summary>
public sealed class AndroidLocationPermissionService : ILocationPermissionService
{
    private readonly ILogger<AndroidLocationPermissionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidLocationPermissionService"/> class.
    /// </summary>
    public AndroidLocationPermissionService(ILogger<AndroidLocationPermissionService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool HasBluetoothAccess =>
        !OperatingSystem.IsAndroidVersionAtLeast(31) || IsGranted(Manifest.Permission.BluetoothConnect);

    /// <inheritdoc />
    public LocationPermissionState GetState()
    {
        if (!IsGranted(Manifest.Permission.AccessFineLocation) && !IsGranted(Manifest.Permission.AccessCoarseLocation))
        {
            return LocationPermissionState.Denied;
        }

        return IsGranted(Manifest.Permission.AccessBackgroundLocation)
            ? LocationPermissionState.Always
            : LocationPermissionState.WhileInUse;
    }

    /// <inheritdoc />
    public Task<LocationPermissionState> RequestForegroundAsync() =>
        RequestAsync<Permissions.LocationWhenInUse>("Foreground location");

    /// <inheritdoc />
    public async Task<LocationPermissionState> RequestBackgroundAsync()
    {
        if (GetState() == LocationPermissionState.Denied)
        {
            return LocationPermissionState.Denied;
        }

        return await RequestAsync<BackgroundLocationPermission>("Background location");
    }

    /// <inheritdoc />
    public async Task<bool> RequestBluetoothAsync()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(31) || HasBluetoothAccess)
        {
            return HasBluetoothAccess;
        }

        try
        {
            ExternalSystemUi.Begin();
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<BluetoothConnectPermission>);
            _logger.LogInformation("Bluetooth permission: {Status}", status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the Bluetooth permission failed");
        }

        return HasBluetoothAccess;
    }

    private static bool IsGranted(string permission) =>
        ContextCompat.CheckSelfPermission(AndroidApplication.Context, permission) == Permission.Granted;

    private async Task<LocationPermissionState> RequestAsync<TPermission>(string name)
        where TPermission : Permissions.BasePermission, new()
    {
        try
        {
            ExternalSystemUi.Begin();
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<TPermission>);
            _logger.LogInformation("{Permission} permission: {Status}", name, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the {Permission} permission failed", name);
        }

        return GetState();
    }

    /// <summary>Background location alone; Android 11+ rejects it when requested together with foreground location.</summary>
    private sealed class BackgroundLocationPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            new[] { (Manifest.Permission.AccessBackgroundLocation, true) };
    }

    /// <summary>Access to paired and connected Bluetooth devices on Android 12+.</summary>
    [SupportedOSPlatform("android31.0")]
    private sealed class BluetoothConnectPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            new[] { (Manifest.Permission.BluetoothConnect, true) };
    }
}
