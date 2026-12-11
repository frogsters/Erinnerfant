using Erinnerfant.Models;

namespace Erinnerfant.Services.Dashboard;

/// <summary>Subtle picture drawn behind a place tile on the start page (issue #29).</summary>
public enum PlaceTileArt
{
    /// <summary>Soft hills with a location pin, for places without a fitting picture.</summary>
    Generic,

    /// <summary>A house, for the own home and family homes.</summary>
    House,

    /// <summary>A pharmacy cross, also for doctors.</summary>
    Pharmacy,

    /// <summary>A school building with a bell tower.</summary>
    School
}

/// <summary>Chooses the picture of a place tile.</summary>
public static class PlaceTileArtResolver
{
    /// <summary>Gets the picture of a place with symbol <paramref name="icon"/>.</summary>
    public static PlaceTileArt For(PlaceIcon icon) => icon switch
    {
        PlaceIcon.Home or PlaceIcon.Family => PlaceTileArt.House,
        PlaceIcon.Pharmacy or PlaceIcon.Doctor => PlaceTileArt.Pharmacy,
        PlaceIcon.School => PlaceTileArt.School,
        _ => PlaceTileArt.Generic
    };
}
