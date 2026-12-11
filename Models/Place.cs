using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// A place of the senior's everyday life. Manual, automatically detected and vehicle places share this
/// structure and are told apart by <see cref="Source"/> and <see cref="Status"/>.
/// </summary>
/// <remarks>
/// Places are condensed data: unlike raw trips they are never purged by the retention period.
/// </remarks>
public class Place
{
    /// <summary>Default radius of a place in meters.</summary>
    public const double DefaultRadiusMeters = 100;

    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the display name, e.g. "Zuhause" or "Billa".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the postal address, or <c>null</c> if unknown.</summary>
    public string? Address { get; set; }

    /// <summary>Gets or sets the latitude in degrees (WGS 84); <c>null</c> only for the vehicle.</summary>
    public double? Latitude { get; set; }

    /// <summary>Gets or sets the longitude in degrees (WGS 84); <c>null</c> only for the vehicle.</summary>
    public double? Longitude { get; set; }

    /// <summary>Gets or sets the radius in meters within which a stay belongs to this place.</summary>
    public double RadiusMeters { get; set; } = DefaultRadiusMeters;

    /// <summary>Gets or sets the optional symbol.</summary>
    public PlaceIcon Icon { get; set; }

    /// <summary>Gets or sets how the place was created.</summary>
    [Indexed]
    public PlaceSource Source { get; set; }

    /// <summary>Gets or sets the lifecycle state.</summary>
    [Indexed]
    public PlaceStatus Status { get; set; }

    /// <summary>Gets or sets the MAC address of the vehicle's paired Bluetooth device; vehicle only.</summary>
    public string? BluetoothDeviceAddress { get; set; }

    /// <summary>Gets or sets the name of the vehicle's paired Bluetooth device; vehicle only.</summary>
    public string? BluetoothDeviceName { get; set; }

    /// <summary>Gets or sets how often the place was visited (stays, or trips for the vehicle).</summary>
    public int VisitCount { get; set; }

    /// <summary>Gets or sets the end of the latest visit in UTC, or <c>null</c> if never visited.</summary>
    public DateTime? LastVisitUtc { get; set; }

    /// <summary>Gets or sets when the place was created in UTC.</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Gets a value indicating whether the place has coordinates.</summary>
    [Ignore]
    public bool HasCoordinates => Latitude is not null && Longitude is not null;
}
