using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Default <see cref="IPlaceOverviewService"/>: active places and suggestions with valid coordinates, unnamed clusters
/// that are not suppressed and the vehicles; the detection radius is the one stored per place, unchanged.
/// </summary>
public sealed class PlaceOverviewService : IPlaceOverviewService
{
    private readonly IPlaceRepository _places;
    private readonly ILogger<PlaceOverviewService> _logger;
    private readonly TimeZoneInfo _timeZone;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceOverviewService"/> class.
    /// </summary>
    /// <param name="places">The stored places and clusters.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="timeZone">The time zone of the visit times; the local one by default.</param>
    public PlaceOverviewService(IPlaceRepository places, ILogger<PlaceOverviewService> logger, TimeZoneInfo? timeZone = null)
    {
        _places = places;
        _logger = logger;
        _timeZone = timeZone ?? TimeZoneInfo.Local;
    }

    /// <inheritdoc />
    public async Task<PlaceOverview> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var places = await _places.GetPlacesAsync().ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var vehicles = await _places.GetVehiclesAsync().ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var clusters = await _places.GetClustersAsync().ConfigureAwait(false);

        var items = new List<PlaceOverviewItem>();
        foreach (var place in places)
        {
            var kind = place.Status switch
            {
                PlaceStatus.Active => PlaceOverviewKind.Place,
                PlaceStatus.Suggested => PlaceOverviewKind.Suggestion,
                _ => (PlaceOverviewKind?)null
            };
            if (kind is { } k)
            {
                items.Add(FromPlace(place, k));
            }
        }

        items.AddRange(vehicles.Select(v => FromPlace(v, PlaceOverviewKind.Vehicle) with { Position = null }));
        items.AddRange(clusters
            .Where(c => c.PlaceId is null && !c.IsSuppressed)
            .Select(c => new PlaceOverviewItem(
                c.Id,
                PlaceOverviewKind.UnnamedCluster,
                AppResources.PlacesOverviewUnnamed,
                null,
                GeoBounds.TryCreate(c.Latitude, c.Longitude),
                Place.DefaultRadiusMeters,
                c.VisitCount,
                ToLocal(c.LastVisitUtc))));

        var invalid = items.Count(i => i.Kind != PlaceOverviewKind.Vehicle && !i.HasPosition);
        if (invalid > 0)
        {
            _logger.LogDebug("{Count} places of the overview have no valid coordinates and are only listed", invalid);
        }

        return new PlaceOverview(items);
    }

    private PlaceOverviewItem FromPlace(Place place, PlaceOverviewKind kind) => new(
        place.Id,
        kind,
        place.Name,
        string.IsNullOrWhiteSpace(place.Address) ? null : place.Address,
        GeoBounds.TryCreate(place.Latitude, place.Longitude),
        place.RadiusMeters,
        place.VisitCount,
        place.LastVisitUtc is { } last ? ToLocal(last) : null);

    private DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _timeZone);
}
