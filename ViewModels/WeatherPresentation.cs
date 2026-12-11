using System.Globalization;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Weather;

namespace Erinnerfant.ViewModels;

/// <summary>Glyphs and German texts of the weather in the start page header (issue #29).</summary>
public static class WeatherPresentation
{
    /// <summary>Gets the icon of a weather; a clear night shows a moon.</summary>
    public static string GetGlyph(WeatherSnapshot weather)
    {
        ArgumentNullException.ThrowIfNull(weather);
        return weather.Condition switch
        {
            WeatherCondition.Clear => weather.IsDay ? Icons.WeatherClear : Icons.WeatherClearNight,
            WeatherCondition.PartlyCloudy => Icons.WeatherPartlyCloudy,
            WeatherCondition.Fog => Icons.WeatherFog,
            WeatherCondition.Drizzle => Icons.WeatherDrizzle,
            WeatherCondition.Rain => Icons.WeatherRain,
            WeatherCondition.Snow => Icons.WeatherSnow,
            WeatherCondition.Thunderstorm => Icons.WeatherThunderstorm,
            _ => Icons.WeatherCloudy
        };
    }

    /// <summary>Gets the short condition text, e.g. "Leicht bewölkt".</summary>
    public static string GetText(WeatherSnapshot weather)
    {
        ArgumentNullException.ThrowIfNull(weather);
        return weather.Condition switch
        {
            WeatherCondition.Clear => weather.IsDay ? AppResources.WeatherClear : AppResources.WeatherClearNight,
            WeatherCondition.PartlyCloudy => AppResources.WeatherPartlyCloudy,
            WeatherCondition.Fog => AppResources.WeatherFog,
            WeatherCondition.Drizzle => AppResources.WeatherDrizzle,
            WeatherCondition.Rain => AppResources.WeatherRain,
            WeatherCondition.Snow => AppResources.WeatherSnow,
            WeatherCondition.Thunderstorm => AppResources.WeatherThunderstorm,
            _ => AppResources.WeatherCloudy
        };
    }

    /// <summary>Gets the temperature rounded to whole degrees, e.g. "3°"; "-0" is shown as "0".</summary>
    public static string GetTemperatureText(WeatherSnapshot weather)
    {
        ArgumentNullException.ThrowIfNull(weather);
        var degrees = (int)Math.Round(weather.TemperatureCelsius, MidpointRounding.AwayFromZero);
        return string.Format(CultureInfo.CurrentCulture, AppResources.WeatherTemperatureFormat, degrees);
    }
}
