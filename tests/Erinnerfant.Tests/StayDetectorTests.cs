using Erinnerfant.Models;
using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

public class StayDetectorTests
{
    private static readonly DateTime Start = new(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc);
    private static readonly PlaceDetectionOptions Options = new();

    [Fact]
    public void StayOfTwelveMinutes_FollowedByDeparture_IsDetected()
    {
        var home = GeoTestData.At(0);
        var samples = GeoTestData.Stay(Start, TimeSpan.FromMinutes(12), home)
            .Append(GeoTestData.Sample(Start.AddMinutes(14), GeoTestData.At(400)))
            .ToList();

        var result = StayDetector.Detect(samples, Options);

        var stay = Assert.Single(result.Stays);
        Assert.Equal(Start, stay.ArrivedAtUtc);
        Assert.Equal(Start.AddMinutes(12), stay.DepartedAtUtc);
        Assert.True(GeoMath.DistanceMeters(home, stay.Center) < 10);
        Assert.Equal(Start.AddMinutes(14), result.PendingFromUtc);
    }

    [Fact]
    public void StayShorterThanTenMinutes_IsIgnored()
    {
        var samples = GeoTestData.Stay(Start, TimeSpan.FromMinutes(8), GeoTestData.At(0))
            .Append(GeoTestData.Sample(Start.AddMinutes(9), GeoTestData.At(500)));

        Assert.Empty(StayDetector.Detect(samples, Options).Stays);
    }

    [Fact]
    public void OngoingStay_IsPendingUntilTheSeniorLeaves()
    {
        var samples = GeoTestData.Stay(Start, TimeSpan.FromMinutes(40), GeoTestData.At(0));

        var result = StayDetector.Detect(samples, Options);

        Assert.Empty(result.Stays);
        Assert.Equal(Start, result.PendingFromUtc);
    }

    [Fact]
    public void WalkingPastPlaces_ProducesNoStay()
    {
        // 1.3 m/s for half an hour: every minute about 80 m further.
        var samples = Enumerable.Range(0, 30).Select(i => GeoTestData.Sample(Start.AddMinutes(i), GeoTestData.At(i * 80), speed: 1.3));

        var result = StayDetector.Detect(samples, Options);

        Assert.Empty(result.Stays);
        Assert.True(result.PendingFromUtc >= Start.AddMinutes(28));
    }

    [Fact]
    public void TwoStaysWithATripBetween_AreBothDetected()
    {
        var samples = GeoTestData.Stay(Start, TimeSpan.FromMinutes(30), GeoTestData.At(0))
            .Concat(Enumerable.Range(1, 5).Select(i => GeoTestData.Sample(Start.AddMinutes(30 + i), GeoTestData.At(i * 400))))
            .Concat(GeoTestData.Stay(Start.AddMinutes(40), TimeSpan.FromMinutes(20), GeoTestData.At(2_400)))
            .Append(GeoTestData.Sample(Start.AddMinutes(65), GeoTestData.At(5_000)));

        var stays = StayDetector.Detect(samples, Options).Stays;

        Assert.Equal(2, stays.Count);
        Assert.True(GeoMath.DistanceMeters(GeoTestData.At(2_400), stays[1].Center) < 10);
    }

    [Fact]
    public void LongGapWhileStandingStill_KeepsOneStay()
    {
        var home = GeoTestData.At(0);
        var samples = new[]
        {
            GeoTestData.Sample(Start, home),
            GeoTestData.Sample(Start.AddHours(5), GeoTestData.Offset(home, 20)),
            GeoTestData.Sample(Start.AddHours(5).AddMinutes(1), GeoTestData.At(300))
        };

        var stay = Assert.Single(StayDetector.Detect(samples, Options).Stays);

        Assert.Equal(TimeSpan.FromHours(5), stay.Duration);
    }

    [Fact]
    public void ImprecisePositions_AreIgnored()
    {
        var samples = GeoTestData.Stay(Start, TimeSpan.FromMinutes(20), GeoTestData.At(0))
            .Append(GeoTestData.Sample(Start.AddMinutes(21), GeoTestData.At(900), accuracy: 1_500))
            .ToList();

        var result = StayDetector.Detect(samples, Options);

        Assert.Empty(result.Stays);
        Assert.Equal(Start, result.PendingFromUtc);
    }

    [Fact]
    public void UnorderedInput_IsSortedByTime()
    {
        var samples = GeoTestData.Stay(Start, TimeSpan.FromMinutes(12), GeoTestData.At(0))
            .Append(GeoTestData.Sample(Start.AddMinutes(13), GeoTestData.At(400)))
            .Reverse();

        Assert.Single(StayDetector.Detect(samples, Options).Stays);
    }

    [Fact]
    public void NoSamples_NothingPending() =>
        Assert.Null(StayDetector.Detect(Array.Empty<LocationSample>(), Options).PendingFromUtc);
}
