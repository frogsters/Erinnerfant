namespace Erinnerfant.Services.Weather;

/// <summary>Settings of <see cref="OpenMeteoWeatherService"/>.</summary>
public sealed class WeatherOptions
{
    /// <summary>Gets or sets the Open-Meteo forecast endpoint; it needs no API key.</summary>
    public Uri Endpoint { get; set; } = new("https://api.open-meteo.com/v1/forecast");

    /// <summary>Gets or sets how long a fetched weather is reused.</summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Gets or sets how long an outdated weather is still shown when a new request fails.</summary>
    public TimeSpan StaleLimit { get; set; } = TimeSpan.FromHours(3);

    /// <summary>Gets or sets the timeout of finding the position, which may take a moment on a cold start.</summary>
    public TimeSpan LocationTimeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>Gets or sets the timeout of the request to the weather service.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets or sets the decimal places of the coordinates sent; one place (about 10 km) keeps the exact position on the
    /// device.
    /// </summary>
    public int CoordinateDecimals { get; set; } = 1;
}
