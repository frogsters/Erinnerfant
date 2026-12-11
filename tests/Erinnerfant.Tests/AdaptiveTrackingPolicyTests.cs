using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

public class AdaptiveTrackingPolicyTests
{
    [Fact]
    public void Intervals_AreFrequentWhenMovingAndMinimalWhenStandingStill()
    {
        var driving = AdaptiveTrackingPolicy.GetInterval(TrackingMode.Driving)!;
        var moving = AdaptiveTrackingPolicy.GetInterval(TrackingMode.Moving)!;
        var standby = AdaptiveTrackingPolicy.GetInterval(TrackingMode.Standby)!;

        Assert.True(driving.Interval < moving.Interval);
        Assert.True(moving.Interval < standby.Interval);
        Assert.Equal(TimeSpan.FromMinutes(5), standby.Interval);
        Assert.Equal(TrackingAccuracy.High, driving.Accuracy);
        Assert.Equal(TrackingAccuracy.LowPower, standby.Accuracy);
        Assert.True(standby.MinimumDistanceMeters > moving.MinimumDistanceMeters);
        Assert.Null(AdaptiveTrackingPolicy.GetInterval(TrackingMode.Off));
    }

    [Theory]
    [InlineData(MotionState.Stationary, false, TrackingMode.Moving, TrackingMode.Standby)]
    [InlineData(MotionState.Walking, false, TrackingMode.Standby, TrackingMode.Moving)]
    [InlineData(MotionState.Driving, false, TrackingMode.Standby, TrackingMode.Moving)]
    [InlineData(MotionState.Stationary, true, TrackingMode.Standby, TrackingMode.Driving)]
    [InlineData(MotionState.Unknown, false, TrackingMode.Standby, TrackingMode.Standby)]
    [InlineData(MotionState.Unknown, false, TrackingMode.Off, TrackingMode.Moving)]
    [InlineData(MotionState.Unknown, false, TrackingMode.Driving, TrackingMode.Moving)]
    public void ResolveMode_FollowsMotionAndTrip(MotionState motion, bool inTrip, TrackingMode current, TrackingMode expected) =>
        Assert.Equal(expected, AdaptiveTrackingPolicy.ResolveMode(motion, inTrip, current));

    [Fact]
    public void Status_HasAnIntervalOnlyWhileActive()
    {
        Assert.False(TrackingStatus.Off.IsActive);
        Assert.Null(TrackingStatus.Off.Interval);
        Assert.Null(new TrackingStatus(TrackingState.PermissionMissing, TrackingMode.Off).Interval);
        Assert.Equal(AdaptiveTrackingPolicy.Standby, new TrackingStatus(TrackingState.Active, TrackingMode.Standby).Interval);
    }
}
