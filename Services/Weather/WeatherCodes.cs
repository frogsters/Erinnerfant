namespace Erinnerfant.Services.Weather;

/// <summary>Maps the WMO weather interpretation codes used by Open-Meteo to <see cref="WeatherCondition"/>.</summary>
public static class WeatherCodes
{
    /// <summary>Gets the condition of a WMO code; unknown codes count as cloudy.</summary>
    public static WeatherCondition ToCondition(int code) => code switch
    {
        0 => WeatherCondition.Clear,
        1 or 2 => WeatherCondition.PartlyCloudy,
        3 => WeatherCondition.Cloudy,
        45 or 48 => WeatherCondition.Fog,
        >= 51 and <= 57 => WeatherCondition.Drizzle,
        (>= 61 and <= 67) or (>= 80 and <= 82) => WeatherCondition.Rain,
        (>= 71 and <= 77) or 85 or 86 => WeatherCondition.Snow,
        >= 95 and <= 99 => WeatherCondition.Thunderstorm,
        _ => WeatherCondition.Cloudy
    };
}
