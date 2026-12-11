using Erinnerfant.Models;
using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

public class VehicleMatcherTests
{
    private static readonly Place Golf = Vehicle("Golf", "00:11:22:33:44:55");
    private static readonly Place Polo = Vehicle("Auto von Anna", "AA:BB:CC:DD:EE:FF");
    private static readonly Place Moped = Vehicle("Moped", null);

    [Fact]
    public void FindByDevice_PicksTheVehicleOfThatDeviceIgnoringCase()
    {
        Assert.Same(Polo, VehicleMatcher.FindByDevice([Golf, Polo, Moped], "aa:bb:cc:dd:ee:ff"));
        Assert.Same(Golf, VehicleMatcher.FindByDevice([Golf, Polo, Moped], "00:11:22:33:44:55"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("11:11:11:11:11:11")]
    public void FindByDevice_ReturnsNullWithoutAMatch(string? address)
    {
        Assert.Null(VehicleMatcher.FindByDevice([Golf, Polo, Moped], address));
    }

    [Fact]
    public void FindForMotionTrip_PicksTheOnlyVehicleWithoutADevice()
    {
        Assert.Same(Moped, VehicleMatcher.FindForMotionTrip([Golf, Moped, Polo]));
    }

    [Fact]
    public void FindForMotionTrip_IsAmbiguousWithoutOrWithSeveralVehiclesWithoutADevice()
    {
        Assert.Null(VehicleMatcher.FindForMotionTrip([Golf, Polo]));
        Assert.Null(VehicleMatcher.FindForMotionTrip([Moped, Vehicle("Roller", null)]));
        Assert.Null(VehicleMatcher.FindForMotionTrip([]));
    }

    [Theory]
    [InlineData("AB:CD", "ab:cd", true)]
    [InlineData("AB:CD", "AB:CE", false)]
    [InlineData("", "", false)]
    [InlineData(null, null, false)]
    public void IsSameDevice_IgnoresCaseAndNeverMatchesEmptyAddresses(string? first, string? second, bool expected)
    {
        Assert.Equal(expected, VehicleMatcher.IsSameDevice(first, second));
    }

    private static Place Vehicle(string name, string? address) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Source = PlaceSource.Vehicle,
        BluetoothDeviceAddress = address
    };
}
