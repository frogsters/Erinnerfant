namespace Erinnerfant.Services.Phone;

/// <summary>
/// Places a call through the platform's telephony service without starting another app (issue #97). While Erinnerfant is
/// the default phone app, the call then shows in Erinnerfant's own call screen, also in the kiosk mode.
/// </summary>
public interface IInAppCallPlacer
{
    /// <summary>Places the call; requires the call permission. Never throws.</summary>
    /// <returns><c>true</c> if the call was handed to the telephony service.</returns>
    Task<bool> PlaceCallAsync(string phoneNumber);
}

/// <summary><see cref="IInAppCallPlacer"/> of platforms without own call handling.</summary>
public sealed class UnsupportedInAppCallPlacer : IInAppCallPlacer
{
    /// <inheritdoc />
    public Task<bool> PlaceCallAsync(string phoneNumber) => Task.FromResult(false);
}
