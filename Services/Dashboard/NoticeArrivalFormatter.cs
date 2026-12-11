using System.Globalization;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Formats when a hint arrived (issue #29): each stacked hint shows only its own arrival time, never a second clock.
/// </summary>
public static class NoticeArrivalFormatter
{
    /// <summary>Gets e.g. "Eingegangen 14:05", "Eingegangen gestern, 14:05" or "Eingegangen am 08.12., 14:05".</summary>
    /// <param name="arrivedAtUtc">When the hint arrived, in UTC.</param>
    /// <param name="timeProvider">Supplies the current time and the local time zone.</param>
    public static string Format(DateTime arrivedAtUtc, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        var zone = timeProvider.LocalTimeZone;
        var arrived = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(arrivedAtUtc, DateTimeKind.Utc), zone);
        var today = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone).Date;
        var culture = CultureInfo.CurrentCulture;
        var time = arrived.ToString("HH:mm", culture);

        if (arrived.Date >= today)
        {
            return string.Format(culture, AppResources.HeadsUpArrivedFormat, time);
        }

        return arrived.Date == today.AddDays(-1)
            ? string.Format(culture, AppResources.HeadsUpArrivedYesterdayFormat, time)
            : string.Format(culture, AppResources.HeadsUpArrivedOnFormat, arrived.ToString("dd.MM.", culture), time);
    }
}
