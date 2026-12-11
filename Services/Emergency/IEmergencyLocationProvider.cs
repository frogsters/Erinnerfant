namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Determines where the senior is when the help button is pressed.
/// </summary>
/// <remarks>
/// On Android the last known position of the GPS, network and fused providers is available even with the
/// screen off; a fresh fix is used when it arrives in time. On iOS a position can only be refreshed while the
/// app is in the foreground.
/// </remarks>
public interface IEmergencyLocationProvider
{
    /// <summary>
    /// Gets the best available position within <paramref name="timeout"/>: a fresh fix if one arrives in time,
    /// otherwise the last known one. Never throws and never asks for permissions.
    /// </summary>
    /// <param name="timeout">Maximum time to wait for a fresh fix.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The position, or <c>null</c> if location access is missing or no position is known.</returns>
    Task<EmergencyLocation?> GetLocationAsync(TimeSpan timeout, CancellationToken cancellationToken = default);
}
