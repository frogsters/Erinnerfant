using Erinnerfant.Models;
using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

/// <summary>The plausibility filter of vehicle trips (issues #22, #26) and the distance it is based on.</summary>
public class TripPlausibilityTests
{
    private static readonly AppSettings Defaults = new();

    [Fact]
    public void Defaults_AreFiveMinutesAndTwoKilometers()
    {
        Assert.Equal(5, Defaults.MinimumTripMinutes);
        Assert.Equal(2000, Defaults.MinimumTripMeters);
    }

    [Theory]
    [InlineData(5.0, 2000.0, true)]
    [InlineData(30.0, 15000.0, true)]
    [InlineData(4.99, 5000.0, false)]
    [InlineData(20.0, 1999.0, false)]
    [InlineData(1.0, 100.0, false)]
    public void Trips_MustReachBothThresholds(double minutes, double meters, bool expected)
    {
        Assert.Equal(expected, TripPlausibility.IsPlausible(TimeSpan.FromMinutes(minutes), meters, Defaults));
    }

    [Fact]
    public void Trips_WithoutKnownDistance_AreNotPlausible()
    {
        Assert.False(TripPlausibility.IsPlausible(TimeSpan.FromHours(1), distanceMeters: null, Defaults));
    }

    [Fact]
    public void Thresholds_FollowTheSettings()
    {
        var lenient = Defaults with { MinimumTripMinutes = 1, MinimumTripMeters = 500 };

        Assert.True(TripPlausibility.IsPlausible(TimeSpan.FromMinutes(2), 600, lenient));
        Assert.False(TripPlausibility.IsPlausible(TimeSpan.FromMinutes(2), 600, Defaults));
    }

    [Fact]
    public void Distance_SumsConsecutiveSamplesAndSkipsInaccurateOnes()
    {
        var samples = new[]
        {
            Sample(48.20, 10),
            Sample(48.50, 900), // GPS jump, skipped
            Sample(48.21, 15),
            Sample(48.22, null)
        };

        Assert.InRange(TripDistance.Calculate(samples), 2200, 2250);
    }

    [Fact]
    public void Distance_OfFewerThanTwoSamples_IsZero()
    {
        Assert.Equal(0, TripDistance.Calculate([]));
        Assert.Equal(0, TripDistance.Calculate([Sample(48.2, 5)]));
    }

    private static LocationSample Sample(double latitude, double? accuracy) =>
        new() { Id = Guid.NewGuid(), Latitude = latitude, Longitude = 16.37, AccuracyMeters = accuracy };
}
