using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

public class GeoMathTests
{
    [Fact]
    public void Distance_ViennaToSalzburg_IsAbout250Kilometers()
    {
        var vienna = new GeoCoordinate(48.2082, 16.3738);
        var salzburg = new GeoCoordinate(47.8095, 13.0550);

        Assert.InRange(GeoMath.DistanceMeters(vienna, salzburg), 249_000, 253_000);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 0)]
    [InlineData(0, 250)]
    [InlineData(-60, 80)]
    public void Distance_MatchesMetricOffsets(double north, double east)
    {
        var distance = GeoMath.DistanceMeters(GeoTestData.Origin, GeoTestData.At(north, east));

        Assert.Equal(Math.Sqrt((north * north) + (east * east)), distance, 0.5);
    }

    [Fact]
    public void Center_AveragesThePositions()
    {
        var center = GeoMath.Center(new[] { GeoTestData.At(-50), GeoTestData.At(50) });

        Assert.Equal(0, GeoMath.DistanceMeters(GeoTestData.Origin, center), 0.5);
        Assert.Throws<ArgumentException>(() => GeoMath.Center(Array.Empty<GeoCoordinate>()));
    }

    [Theory]
    [InlineData(48.2, 16.3, true)]
    [InlineData(-91, 0, false)]
    [InlineData(0, 181, false)]
    [InlineData(double.NaN, 0, false)]
    public void IsValid_ChecksTheRanges(double latitude, double longitude, bool expected) =>
        Assert.Equal(expected, new GeoCoordinate(latitude, longitude).IsValid);
}
