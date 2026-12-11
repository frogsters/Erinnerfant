using Erinnerfant.Models;
using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

/// <summary>Builds positions and raw samples at metric offsets from a fixed origin in Vienna.</summary>
internal static class GeoTestData
{
    public static readonly GeoCoordinate Origin = new(48.2082, 16.3738);

    private const double MetersPerDegreeLatitude = Math.PI / 180 * GeoMath.EarthRadiusMeters;

    /// <summary>Gets the position <paramref name="northMeters"/> north and <paramref name="eastMeters"/> east of <paramref name="from"/>.</summary>
    public static GeoCoordinate Offset(GeoCoordinate from, double northMeters, double eastMeters = 0) => new(
        from.Latitude + (northMeters / MetersPerDegreeLatitude),
        from.Longitude + (eastMeters / (MetersPerDegreeLatitude * Math.Cos(from.Latitude * Math.PI / 180))));

    public static GeoCoordinate At(double northMeters, double eastMeters = 0) => Offset(Origin, northMeters, eastMeters);

    public static LocationSample Sample(DateTime timestampUtc, GeoCoordinate position, double? speed = null, double? accuracy = null) => new()
    {
        Id = Guid.NewGuid(),
        TimestampUtc = timestampUtc,
        Latitude = position.Latitude,
        Longitude = position.Longitude,
        SpeedMetersPerSecond = speed,
        AccuracyMeters = accuracy
    };

    /// <summary>Samples every <paramref name="step"/> from <paramref name="start"/> for <paramref name="duration"/> around <paramref name="position"/>, jittering by a few meters.</summary>
    public static IEnumerable<LocationSample> Stay(DateTime start, TimeSpan duration, GeoCoordinate position, TimeSpan? step = null)
    {
        var interval = step ?? TimeSpan.FromMinutes(2);
        var index = 0;
        for (var time = start; time <= start + duration; time += interval, index++)
        {
            var jitter = (index % 3) - 1;
            yield return Sample(time, Offset(position, jitter * 8, -jitter * 5), speed: 0);
        }
    }
}
