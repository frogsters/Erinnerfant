using Erinnerfant.Models;
using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

public class TripDetectorTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DrivingDetectionOptions Options = new();

    [Fact]
    public void BluetoothConnecting_StartsATripEvenWhileStandingStill()
    {
        var transition = TripDetector.Evaluate(TripState.Idle, MotionState.Stationary, vehicleConnected: true, Now, Options);

        Assert.Equal(TripAction.Start, transition.Action);
        Assert.Equal(DriveTripTrigger.Bluetooth, transition.State.ActiveTrigger);
    }

    [Fact]
    public void BluetoothDisconnecting_EndsTheBluetoothTrip()
    {
        var state = new TripState(DriveTripTrigger.Bluetooth, null);

        Assert.Equal(TripAction.None, TripDetector.Evaluate(state, MotionState.Stationary, true, Now, Options).Action);
        var end = TripDetector.Evaluate(state, MotionState.Driving, false, Now, Options);

        Assert.Equal(TripAction.End, end.Action);
        Assert.False(end.State.IsInTrip);
    }

    [Fact]
    public void DrivingWithoutBluetooth_StartsAMotionTrip()
    {
        var transition = TripDetector.Evaluate(TripState.Idle, MotionState.Driving, false, Now, Options);

        Assert.Equal(TripAction.Start, transition.Action);
        Assert.Equal(DriveTripTrigger.Motion, transition.State.ActiveTrigger);
    }

    [Theory]
    [InlineData(MotionState.Walking)]
    [InlineData(MotionState.Stationary)]
    [InlineData(MotionState.Unknown)]
    public void NotDriving_StartsNothing(MotionState motion) =>
        Assert.Equal(TripAction.None, TripDetector.Evaluate(TripState.Idle, motion, false, Now, Options).Action);

    [Fact]
    public void MotionTrip_SurvivesAShortStopAndEndsAfterTheDelayAtTheLastDrivingTime()
    {
        var state = new TripState(DriveTripTrigger.Motion, Now);

        var trafficLight = TripDetector.Evaluate(state, MotionState.Stationary, false, Now.AddMinutes(2), Options);
        Assert.Equal(TripAction.None, trafficLight.Action);

        var parked = TripDetector.Evaluate(trafficLight.State, MotionState.Walking, false, Now.AddMinutes(3), Options);
        Assert.Equal(TripAction.End, parked.Action);
        Assert.Equal(Now, parked.AtUtc);
    }

    [Fact]
    public void MotionTrip_KeepsTrackOfTheLatestDriving()
    {
        var state = new TripState(DriveTripTrigger.Motion, Now);

        var transition = TripDetector.Evaluate(state, MotionState.Driving, false, Now.AddMinutes(10), Options);

        Assert.Equal(Now.AddMinutes(10), transition.State.LastDrivingUtc);
    }

    [Fact]
    public void BluetoothConnectingDuringAMotionTrip_ConfirmsTheVehicle()
    {
        var transition = TripDetector.Evaluate(new TripState(DriveTripTrigger.Motion, Now), MotionState.Driving, true, Now, Options);

        Assert.Equal(TripAction.ConfirmVehicle, transition.Action);
        Assert.Equal(DriveTripTrigger.Bluetooth, transition.State.ActiveTrigger);
    }
}
