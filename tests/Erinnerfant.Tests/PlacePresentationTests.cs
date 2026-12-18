using Erinnerfant.Models;
using Erinnerfant.Resources;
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

    [Fact]
    public void SelectableIcons_OfferFriendsRightAfterFamily()
    {
        var icons = PlacePresentation.SelectableIcons.ToList();

        Assert.Equal(icons.IndexOf(PlaceIcon.Family) + 1, icons.IndexOf(PlaceIcon.Friends));
        Assert.Equal(icons.Count, icons.Distinct().Count());
    }

    [Fact]
    public void Friends_KeepsTheStoredValuesOfTheOtherSymbols()
    {
        Assert.Equal(10, (int)PlaceIcon.Friends);
        Assert.Equal(9, (int)PlaceIcon.School);
        Assert.Equal(2, (int)PlaceIcon.Family);
    }

    [Fact]
    public void Friends_HasItsOwnGlyphAndCaption()
    {
        Assert.Equal(Icons.Friends, PlacePresentation.GetGlyph(PlaceIcon.Friends));
        Assert.NotEqual(PlacePresentation.GetGlyph(PlaceIcon.Family), PlacePresentation.GetGlyph(PlaceIcon.Friends));
        Assert.Equal("Freunde", PlacePresentation.GetIconTitle(PlaceIcon.Friends));
    }

    [Fact]
    public void EverySelectableIcon_HasAGlyphAndACaption()
    {
        foreach (var icon in PlacePresentation.SelectableIcons)
        {
            Assert.False(string.IsNullOrEmpty(PlacePresentation.GetGlyph(icon)));
            Assert.False(string.IsNullOrWhiteSpace(PlacePresentation.GetIconTitle(icon)));
        }

        var glyphs = PlacePresentation.SelectableIcons.Select(PlacePresentation.GetGlyph).ToList();
        Assert.Equal(glyphs.Count, glyphs.Distinct().Count());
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
