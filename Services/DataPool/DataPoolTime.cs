namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Converts between UTC and the user's local time for the data pool sources, independent of the
/// <see cref="DateTimeKind"/> stored values come back with.
/// </summary>
internal static class DataPoolTime
{
    /// <summary>Converts a UTC instant into local time in <paramref name="zone"/>.</summary>
    public static DateTime ToLocal(DateTime utc, TimeZoneInfo zone) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone), DateTimeKind.Unspecified);

    /// <summary>Converts a local time in <paramref name="zone"/> into UTC.</summary>
    public static DateTime ToUtc(DateTime local, TimeZoneInfo zone)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);

        // Wall clock times skipped by a daylight saving change do not exist; they count as one hour later.
        if (zone.IsInvalidTime(unspecified))
        {
            unspecified = unspecified.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(unspecified, zone);
    }
}
