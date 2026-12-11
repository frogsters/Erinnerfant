namespace Erinnerfant.Services.Weather;

/// <summary>Provides the current weather for the start page header (issue #29).</summary>
public interface IWeatherService
{
    /// <summary>
    /// Gets the current weather, from a short-lived cache when possible. Never asks for a permission: without location
    /// access, a position or internet the result is <c>null</c> and the header simply leaves the weather out.
    /// </summary>
    Task<WeatherSnapshot?> GetCurrentAsync(CancellationToken cancellationToken = default);
}
