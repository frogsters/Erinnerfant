namespace Erinnerfant.Services.Weather;

/// <summary>The current weather at the senior's approximate position.</summary>
/// <param name="TemperatureCelsius">Air temperature in degrees Celsius.</param>
/// <param name="Condition">Simplified sky condition.</param>
/// <param name="IsDay">Whether the sun is up, e.g. to show a moon instead of a sun.</param>
/// <param name="RetrievedAt">When the weather was fetched.</param>
public sealed record WeatherSnapshot(double TemperatureCelsius, WeatherCondition Condition, bool IsDay, DateTimeOffset RetrievedAt);
