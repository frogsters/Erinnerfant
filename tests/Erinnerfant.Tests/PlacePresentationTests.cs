using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

public class PlacePresentationTests
{
    [Fact]
    public void VehicleDetail_NamesTheBluetoothDeviceAndCountsTrips()
    {
        var vehicle = Vehicle(deviceName: "VW Radio", address: "00:11:22:33:44:55", trips: 3);

        Assert.Equal(
            $"{string.Format(AppResources.PlacesVehicleBluetoothFormat, "VW Radio")} · {string.Format(AppResources.VehicleTripCountFormat, 3)}",
            PlacePresentation.GetDetail(vehicle));
    }

    [Fact]
    public void VehicleDetail_FallsBackToTheAddressOfAnUnnamedDevice()
    {
        var vehicle = Vehicle(deviceName: null, address: "00:11:22:33:44:55", trips: 0);

        Assert.Equal(string.Format(AppResources.PlacesVehicleBluetoothFormat, "00:11:22:33:44:55"), PlacePresentation.GetDetail(vehicle));
    }

    [Fact]
    public void VehicleDetail_WithoutADevice_ExplainsTheDetectionBySpeed()
    {
        var vehicle = Vehicle(deviceName: null, address: null, trips: 0);

        Assert.Equal(AppResources.PlacesVehicleMotion, PlacePresentation.GetDetail(vehicle));
    }

    [Fact]
    public void ManualPlaceDetail_StaysUnchanged()
    {
        var place = new Place { Name = "Zuhause", Source = PlaceSource.Manual, Address = "Ringstraße 1", VisitCount = 2 };

        Assert.Equal($"Ringstraße 1 · {string.Format(AppResources.PlaceVisitCountFormat, 2)}", PlacePresentation.GetDetail(place));
    }

    private static Place Vehicle(string? deviceName, string? address, int trips) => new()
    {
        Name = "Golf",
        Source = PlaceSource.Vehicle,
        Icon = PlaceIcon.Car,
        BluetoothDeviceName = deviceName,
        BluetoothDeviceAddress = address,
        VisitCount = trips
    };
}
