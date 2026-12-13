namespace Erinnerfant.Services.Places;

/// <summary>One entry of the places overview (issue #77).</summary>
/// <param name="Id">The place, vehicle or cluster id.</param>
/// <param name="Kind">What the entry stands for.</param>
/// <param name="Name">The name shown; a neutral caption for unnamed clusters.</param>
/// <param name="Address">The address, if known.</param>
/// <param name="Position">The valid position, or <c>null</c>; entries without one are only listed.</param>
/// <param name="RadiusMeters">The detection radius drawn around the place.</param>
/// <param name="VisitCount">The number of visits.</param>
/// <param name="LastVisitLocal">The last visit in local time, if any.</param>
public sealed record PlaceOverviewItem(
    Guid Id,
    PlaceOverviewKind Kind,
    string Name,
    string? Address,
    GeoCoordinate? Position,
    double RadiusMeters,
    int VisitCount,
    DateTime? LastVisitLocal)
{
    /// <summary>Gets a value indicating whether the entry has a valid position.</summary>
    public bool HasPosition => Position is not null;
}
