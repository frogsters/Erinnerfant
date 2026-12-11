using Erinnerfant.Services.Kiosk;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places.Maui;

/// <summary>
/// <see cref="IMapLauncher"/> backed by MAUI <see cref="IMap"/>; a pinned kiosk mode is paused first, as Android does
/// not start the map app while another app is pinned.
/// </summary>
public sealed class MauiMapLauncher : IMapLauncher
{
    private readonly IMap _map;
    private readonly IKioskService _kiosk;
    private readonly ILogger<MauiMapLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiMapLauncher"/> class.
    /// </summary>
    public MauiMapLauncher(IMap map, IKioskService kiosk, ILogger<MauiMapLauncher> logger)
    {
        _map = map;
        _kiosk = kiosk;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> ShowAsync(GeoCoordinate position, string name) =>
        OpenAsync(position, new MapLaunchOptions { Name = name });

    /// <inheritdoc />
    public Task<bool> NavigateAsync(GeoCoordinate position, string name) =>
        OpenAsync(position, new MapLaunchOptions { Name = name, NavigationMode = NavigationMode.Walking });

    private async Task<bool> OpenAsync(GeoCoordinate position, MapLaunchOptions options)
    {
        try
        {
            _kiosk.PrepareForExternalApp();
            return await _map.TryOpenAsync(position.Latitude, position.Longitude, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opening the map failed");
            return false;
        }
    }
}
