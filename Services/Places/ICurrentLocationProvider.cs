namespace Erinnerfant.Services.Places;

/// <summary>Gets the device's current position, e.g. to create a place where the admin stands.</summary>
public interface ICurrentLocationProvider
{
    /// <summary>
    /// Gets the current position, asking for location access while in use if needed; <c>null</c> if it is
    /// denied or no position could be determined. Never throws.
    /// </summary>
    Task<GeoCoordinate?> GetCurrentLocationAsync(CancellationToken cancellationToken = default);
}
