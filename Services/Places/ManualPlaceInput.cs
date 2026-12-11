using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>The values of a manually entered place.</summary>
/// <param name="Id">The place to update, or <c>null</c> for a new place.</param>
/// <param name="Name">Display name; surrounding whitespace is removed.</param>
/// <param name="Address">Optional postal address.</param>
/// <param name="Coordinate">Position of the place.</param>
/// <param name="RadiusMeters">Radius within which a stay belongs to the place, see <see cref="PlaceRadius"/>.</param>
/// <param name="Icon">Optional symbol.</param>
public sealed record ManualPlaceInput(
    Guid? Id,
    string Name,
    string? Address,
    GeoCoordinate Coordinate,
    double RadiusMeters,
    PlaceIcon Icon);
