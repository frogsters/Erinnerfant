namespace Erinnerfant.Services.Places;

/// <summary>The data of the places overview (issue #77): every entry and the start section of the map.</summary>
/// <param name="Items">The places, suggestions, unnamed clusters and vehicles.</param>
public sealed record PlaceOverview(IReadOnlyList<PlaceOverviewItem> Items)
{
    /// <summary>Gets the empty overview.</summary>
    public static PlaceOverview Empty { get; } = new([]);

    /// <summary>Gets the entries drawn on the map with <paramref name="filter"/>.</summary>
    public IReadOnlyList<PlaceOverviewItem> MapItems(PlaceOverviewFilter filter) =>
        Items.Where(i => PlaceOverviewVisibility.IsOnMap(i, filter)).ToList();

    /// <summary>Gets the entries of the list: the confirmed places and the vehicles, by name.</summary>
    public IReadOnlyList<PlaceOverviewItem> ListItems() =>
        Items.Where(PlaceOverviewVisibility.IsInList).OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Gets the start section of the map around the entries visible with <paramref name="filter"/>.</summary>
    public GeoBounds? Bounds(PlaceOverviewFilter filter) => GeoBounds.Around(MapItems(filter).Select(i => i.Position!.Value));
}
