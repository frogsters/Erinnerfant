using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Places;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Localized texts and icons describing places and the location tracking.
/// </summary>
public static class PlacePresentation
{
    /// <summary>Gets the symbols offered for manual places in display order.</summary>
    public static IReadOnlyList<PlaceIcon> SelectableIcons { get; } =
    [
        PlaceIcon.None, PlaceIcon.Home, PlaceIcon.Family, PlaceIcon.Friends, PlaceIcon.Doctor,
        PlaceIcon.Pharmacy, PlaceIcon.Shop, PlaceIcon.Church, PlaceIcon.Park, PlaceIcon.School
    ];

    /// <summary>Gets the glyph of a place symbol.</summary>
    public static string GetGlyph(PlaceIcon icon) => icon switch
    {
        PlaceIcon.Home => Icons.Home,
        PlaceIcon.Family => Icons.Family,
        PlaceIcon.Friends => Icons.Friends,
        PlaceIcon.Doctor => Icons.Doctor,
        PlaceIcon.Pharmacy => Icons.Pharmacy,
        PlaceIcon.Shop => Icons.Shop,
        PlaceIcon.Church => Icons.Church,
        PlaceIcon.Park => Icons.Park,
        PlaceIcon.Car => Icons.Car,
        PlaceIcon.School => Icons.School,
        _ => Icons.Place
    };

    /// <summary>Gets the caption of a place symbol.</summary>
    public static string GetIconTitle(PlaceIcon icon) => icon switch
    {
        PlaceIcon.Home => AppResources.PlaceIconHome,
        PlaceIcon.Family => AppResources.PlaceIconFamily,
        PlaceIcon.Friends => AppResources.PlaceIconFriends,
        PlaceIcon.Doctor => AppResources.PlaceIconDoctor,
        PlaceIcon.Pharmacy => AppResources.PlaceIconPharmacy,
        PlaceIcon.Shop => AppResources.PlaceIconShop,
        PlaceIcon.Church => AppResources.PlaceIconChurch,
        PlaceIcon.Park => AppResources.PlaceIconPark,
        PlaceIcon.Car => AppResources.PlaceIconCar,
        PlaceIcon.School => AppResources.PlaceIconSchool,
        _ => AppResources.PlaceIconNone
    };

    /// <summary>Gets the detail line of a place: address or origin, and the number of visits (trips for a vehicle).</summary>
    public static string GetDetail(Place place)
    {
        ArgumentNullException.ThrowIfNull(place);
        var origin = place.Source == PlaceSource.Vehicle
            ? GetVehicleOrigin(place)
            : place.Address
                ?? (place.Source == PlaceSource.AutoDetected ? AppResources.PlaceSourceAutoDetected : AppResources.PlaceSourceManual);
        var countFormat = place.Source == PlaceSource.Vehicle ? AppResources.VehicleTripCountFormat : AppResources.PlaceVisitCountFormat;
        return place.VisitCount > 0
            ? $"{origin} · {string.Format(countFormat, place.VisitCount)}"
            : origin;
    }

    /// <summary>Gets the headline of the tracking indicator.</summary>
    public static string GetStatusText(TrackingStatus status) => status.State switch
    {
        TrackingState.Active => AppResources.TrackingStatusActive,
        TrackingState.PermissionMissing => AppResources.TrackingStatusPermissionMissing,
        TrackingState.Unsupported => AppResources.TrackingStatusUnsupported,
        _ => AppResources.TrackingStatusOff
    };

    /// <summary>Gets the power mode line of the tracking indicator; empty while not active.</summary>
    public static string GetModeText(TrackingStatus status) => status.IsActive
        ? status.Mode switch
        {
            TrackingMode.Standby => AppResources.TrackingModeStandby,
            TrackingMode.Driving => AppResources.TrackingModeDriving,
            _ => AppResources.TrackingModeMoving
        }
        : string.Empty;

    /// <summary>Gets the glyph of the tracking state.</summary>
    public static string GetStatusGlyph(TrackingStatus status) => status.IsActive ? Icons.Place : Icons.PlaceOff;

    /// <summary>Gets the glyph of the power mode; empty while not active.</summary>
    public static string GetModeGlyph(TrackingStatus status) => status.IsActive
        ? status.Mode switch
        {
            TrackingMode.Standby => Icons.BatterySaver,
            TrackingMode.Driving => Icons.Car,
            _ => Icons.Walk
        }
        : string.Empty;

    private static string GetVehicleOrigin(Place vehicle)
    {
        var device = vehicle.BluetoothDeviceName ?? vehicle.BluetoothDeviceAddress;
        return device is null ? AppResources.PlacesVehicleMotion : string.Format(AppResources.PlacesVehicleBluetoothFormat, device);
    }
}
