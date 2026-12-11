namespace Erinnerfant.Services.Places;

/// <summary>Opens a place in the device's map app.</summary>
public interface IMapLauncher
{
    /// <summary>Shows the position on the map.</summary>
    /// <returns><c>true</c> if the map app opened.</returns>
    Task<bool> ShowAsync(GeoCoordinate position, string name);

    /// <summary>Starts walking directions to the position.</summary>
    /// <returns><c>true</c> if the map app opened.</returns>
    Task<bool> NavigateAsync(GeoCoordinate position, string name);
}
