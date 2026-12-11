using Erinnerfant.Models;
using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

public class MotionClassifierTests
{
    private static readonly DateTime Start = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DrivingDetectionOptions Options = new();

    [Fact]
    public void FiftyKilometersPerHourOnAStraightRoad_IsDriving()
    {
        // 13.9 m/s, a fix every 15 seconds.
        var samples = Track(count: 6, step: TimeSpan.FromSeconds(15), metersPerStep: 208, reportedSpeed: null);

        Assert.Equal(MotionState.Driving, MotionClassifier.Classify(samples, Options));
    }

    [Fact]
    public void Walking_IsNotDriving()
    {
        var samples = Track(count: 6, step: TimeSpan.FromSeconds(30), metersPerStep: 40, reportedSpeed: 1.3);

        Assert.Equal(MotionState.Walking, MotionClassifier.Classify(samples, Options));
    }

    [Fact]
    public void FastButZigZaggingPositions_AreGpsJitterAndNotDriving()
    {
        // Jumping 150 m back and forth every 10 seconds is "fast", but the route is not straight.
        var samples = Enumerable.Range(0, 6)
            .Select(i => GeoTestData.Sample(Start.AddSeconds(i * 10), GeoTestData.At(i % 2 == 0 ? 0 : 150)))
            .ToList();

        Assert.Equal(MotionState.Walking, MotionClassifier.Classify(samples, Options));
    }

    [Fact]
    public void ASingleFastSegment_IsNotYetDriving()
    {
        var samples = Track(count: 2, step: TimeSpan.FromSeconds(10), metersPerStep: 200, reportedSpeed: null);

        Assert.NotEqual(MotionState.Driving, MotionClassifier.Classify(samples, Options));
    }

    [Fact]
    public void ReportedSpeed_WinsOverComputedSpeed()
    {
        var samples = Track(count: 5, step: TimeSpan.FromSeconds(15), metersPerStep: 20, reportedSpeed: 15);

        Assert.Equal(MotionState.Driving, MotionClassifier.Classify(samples, Options));
    }

    [Fact]
    public void StandingStillForMinutes_IsStationary()
    {
        var samples = GeoTestData.Stay(Start, TimeSpan.FromMinutes(4), GeoTestData.At(0), TimeSpan.FromMinutes(1)).ToList();

        Assert.Equal(MotionState.Stationary, MotionClassifier.Classify(samples, Options));
    }

    [Fact]
    public void StandingStillOnlyBriefly_IsUnknown()
    {
        var samples = GeoTestData.Stay(Start, TimeSpan.FromSeconds(40), GeoTestData.At(0), TimeSpan.FromSeconds(20)).ToList();

        Assert.Equal(MotionState.Unknown, MotionClassifier.Classify(samples, Options));
    }

    [Fact]
    public void TooFewSamples_AreUnknown()
    {
        Assert.Equal(MotionState.Unknown, MotionClassifier.Classify(Array.Empty<LocationSample>(), Options));
        Assert.Equal(MotionState.Unknown, MotionClassifier.Classify(new[] { GeoTestData.Sample(Start, GeoTestData.At(0)) }, Options));
    }

    [Fact]
    public void OnlyTheRecentWindowCounts()
    {
        var oldDrive = Track(count: 6, step: TimeSpan.FromSeconds(15), metersPerStep: 208, reportedSpeed: null);
        var nowStanding = GeoTestData.Stay(Start.AddMinutes(10), TimeSpan.FromMinutes(3), GeoTestData.At(5_000), TimeSpan.FromSeconds(30));

        Assert.Equal(MotionState.Stationary, MotionClassifier.Classify(oldDrive.Concat(nowStanding), Options));
    }

    [Fact]
    public void LeavingAfterALongStandby_IsWalking()
    {
        var samples = new[]
        {
            GeoTestData.Sample(Start, GeoTestData.At(0)),
            GeoTestData.Sample(Start.AddHours(3), GeoTestData.At(60), speed: 1.2)
        };

        Assert.Equal(MotionState.Walking, MotionClassifier.Classify(samples, Options));
    }

    private static List<LocationSample> Track(int count, TimeSpan step, double metersPerStep, double? reportedSpeed) =>
        Enumerable.Range(0, count)
            .Select(i => GeoTestData.Sample(Start + (step * i), GeoTestData.At(i * metersPerStep, i * 2), reportedSpeed))
            .ToList();
}
