using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Features;

namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Data pool source of the <see cref="PlaceVisit"/>s: stays at known places and trips with the vehicle.
/// Visits of clusters without a place yet and of places the admin deleted are left out.
/// </summary>
public sealed class PlaceDataPoolSource : IDataPoolSource
{
    private readonly IPlaceRepository _places;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceDataPoolSource"/> class.
    /// </summary>
    public PlaceDataPoolSource(IPlaceRepository places, TimeProvider timeProvider)
    {
        _places = places;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public DataPoolSourceKind Kind => DataPoolSourceKind.Place;

    /// <inheritdoc />
    public string? RequiredFeature => FeatureNames.Places;

    /// <inheritdoc />
    public async Task<IReadOnlyList<DataPoolEntry>> GetEntriesAsync(DataPoolRange range, CancellationToken cancellationToken = default)
    {
        var zone = _timeProvider.LocalTimeZone;
        var visits = await _places.GetVisitsAsync(range.GetStartUtc(zone), range.GetEndUtc(zone));
        if (visits.Count == 0)
        {
            return [];
        }

        var places = (await _places.GetPlacesAsync(includeDismissed: true))
            .Where(p => p.Status != PlaceStatus.Dismissed)
            .ToDictionary(p => p.Id);

        var entries = new List<DataPoolEntry>(visits.Count);
        foreach (var visit in visits)
        {
            if (visit.PlaceId is not { } placeId || !places.TryGetValue(placeId, out var place))
            {
                continue;
            }

            var duration = visit.DepartedAtUtc - visit.ArrivedAtUtc;
            entries.Add(new DataPoolEntry
            {
                Kind = DataPoolSourceKind.Place,
                SourceEntityId = visit.Id,
                TimestampUtc = DateTime.SpecifyKind(visit.ArrivedAtUtc, DateTimeKind.Utc),
                LocalTime = DataPoolTime.ToLocal(visit.ArrivedAtUtc, zone),
                Title = place.Name,
                Duration = duration > TimeSpan.Zero ? duration : null,
                RelatedPlaceId = place.Id,
                PlaceIcon = place.Icon,
                IsVehicleTrip = place.Source == PlaceSource.Vehicle,
                IsExcludedFromScoring = visit.IsExcludedFromScoring
            });
        }

        return entries;
    }
}
