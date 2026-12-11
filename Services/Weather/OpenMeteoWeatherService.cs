using System.Globalization;
using System.Text.Json;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Weather;

/// <summary>
/// <see cref="IWeatherService"/> backed by the free Open-Meteo API. Only a coarse position is sent, a fetched weather
/// is cached and failures fall back to the last weather or to none.
/// </summary>
public sealed class OpenMeteoWeatherService : IWeatherService, IDisposable
{
    private readonly HttpClient _http;
    private readonly WeatherOptions _options;
    private readonly ICurrentLocationProvider _location;
    private readonly ILocationPermissionService _permissions;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OpenMeteoWeatherService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private WeatherSnapshot? _cached;

    /// <summary>
    /// Initializes a new instance of the <see cref="OpenMeteoWeatherService"/> class.
    /// </summary>
    public OpenMeteoWeatherService(
        HttpClient http,
        WeatherOptions options,
        ICurrentLocationProvider location,
        ILocationPermissionService permissions,
        TimeProvider timeProvider,
        ILogger<OpenMeteoWeatherService> logger)
    {
        _http = http;
        _options = options;
        _location = location;
        _permissions = permissions;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WeatherSnapshot?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var now = _timeProvider.GetUtcNow();
            if (_cached is not null && now - _cached.RetrievedAt < _options.CacheDuration)
            {
                return _cached;
            }

            var fetched = await FetchAsync(now, cancellationToken);
            if (fetched is not null)
            {
                _cached = fetched;
                return fetched;
            }

            return _cached is not null && now - _cached.RetrievedAt < _options.StaleLimit ? _cached : null;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    /// <summary>Reads the current weather from an Open-Meteo response; <c>null</c> if the response lacks it.</summary>
    internal static WeatherSnapshot? Parse(string json, DateTimeOffset retrievedAt)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("current", out var current)
            || !current.TryGetProperty("temperature_2m", out var temperature)
            || !current.TryGetProperty("weather_code", out var code))
        {
            return null;
        }

        var isDay = !current.TryGetProperty("is_day", out var day) || day.GetInt32() != 0;
        return new WeatherSnapshot(temperature.GetDouble(), WeatherCodes.ToCondition(code.GetInt32()), isDay, retrievedAt);
    }

    /// <summary>Builds the request URI with the position rounded to <see cref="WeatherOptions.CoordinateDecimals"/>.</summary>
    internal Uri BuildRequestUri(GeoCoordinate position)
    {
        var latitude = Math.Round(position.Latitude, _options.CoordinateDecimals).ToString(CultureInfo.InvariantCulture);
        var longitude = Math.Round(position.Longitude, _options.CoordinateDecimals).ToString(CultureInfo.InvariantCulture);
        return new Uri($"{_options.Endpoint}?latitude={latitude}&longitude={longitude}&current=temperature_2m,weather_code,is_day&timezone=auto");
    }

    private async Task<WeatherSnapshot?> FetchAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (_permissions.GetState() == LocationPermissionState.Denied)
        {
            return null;
        }

        try
        {
            GeoCoordinate? position;
            using (var locationTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                locationTimeout.CancelAfter(_options.LocationTimeout);
                position = await _location.GetApproximateLocationAsync(locationTimeout.Token);
            }

            if (position is not { } coordinate)
            {
                _logger.LogInformation("Weather skipped: no position available");
                return null;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_options.RequestTimeout);
            using var response = await _http.GetAsync(BuildRequestUri(coordinate), timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Weather request failed with {Status}", (int)response.StatusCode);
                return null;
            }

            var snapshot = Parse(await response.Content.ReadAsStringAsync(timeout.Token), now);
            if (snapshot is null)
            {
                _logger.LogWarning("Weather response had no current weather");
            }

            return snapshot;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("Weather request timed out");
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Weather unavailable");
            return null;
        }
    }
}
