using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Default <see cref="IPlaceLearningService"/> on top of <see cref="StayDetector"/> and <see cref="PlaceSuggestionPolicy"/>.
/// </summary>
/// <remarks>Only condensed data is written; nothing here creates events or recall tasks.</remarks>
public sealed class PlaceLearningService : IPlaceLearningService
{
    private readonly ILocationHistoryRepository _history;
    private readonly IPlaceRepository _places;
    private readonly IPlaceTrackingSettingsStore _settings;
    private readonly IPlaceGeocoder _geocoder;
    private readonly PlaceDetectionOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PlaceLearningService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceLearningService"/> class.
    /// </summary>
    public PlaceLearningService(
        ILocationHistoryRepository history,
        IPlaceRepository places,
        IPlaceTrackingSettingsStore settings,
        IPlaceGeocoder geocoder,
        PlaceDetectionOptions options,
        TimeProvider timeProvider,
        ILogger<PlaceLearningService> logger)
    {
        _history = history;
        _places = places;
        _settings = settings;
        _geocoder = geocoder;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<int> ProcessPendingStaysAsync(CancellationToken cancellationToken = default)
    {
        var from = (await _settings.GetAsync()).StaysProcessedUntilUtc ?? DateTime.MinValue;
        var samples = await _history.GetSamplesAsync(from, _options.MaxSamplesPerRun);
        if (samples.Count == 0)
        {
            return 0;
        }

        var result = StayDetector.Detect(samples, _options);
        foreach (var stay in result.Stays)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await RecordStayAsync(stay, cancellationToken);
        }

        var next = result.PendingFromUtc ?? samples[^1].TimestampUtc.AddTicks(1);
        if (next == from && samples.Count == _options.MaxSamplesPerRun)
        {
            // One open group fills the whole batch; skip it rather than checking the same positions forever.
            _logger.LogWarning("Stay check skipped {Count} positions of one long open stay", samples.Count);
            next = samples[^1].TimestampUtc;
        }

        await _settings.UpdateAsync(s => s.StaysProcessedUntilUtc = next);
        if (result.Stays.Count > 0)
        {
            _logger.LogInformation("Recorded {Count} stays", result.Stays.Count);
        }

        return result.Stays.Count;
    }

    private async Task RecordStayAsync(DetectedStay stay, CancellationToken cancellationToken)
    {
        var places = await _places.GetPlacesAsync(includeDismissed: true);
        var cluster = PlaceSuggestionPolicy.FindCluster(await _places.GetClustersAsync(), stay.Center, _options.ClusterRadiusMeters)
            ?? new LocationCluster { Id = Guid.NewGuid() };
        AddStay(cluster, stay);

        var visit = new PlaceVisit
        {
            Id = Guid.NewGuid(),
            ClusterId = cluster.Id,
            ArrivedAtUtc = stay.ArrivedAtUtc,
            DepartedAtUtc = stay.DepartedAtUtc
        };

        Place? place = null;
        var decision = PlaceSuggestionPolicy.Decide(cluster, places, _options);
        switch (decision.Kind)
        {
            case PlaceDecisionKind.LinkToPlace:
                place = decision.Place!;
                place.VisitCount++;
                place.LastVisitUtc = Max(place.LastVisitUtc, stay.DepartedAtUtc);
                break;
            case PlaceDecisionKind.Suppress:
                cluster.IsSuppressed = true;
                cluster.PlaceId ??= decision.Place?.Id;
                break;
            case PlaceDecisionKind.Suggest:
                place = await CreateSuggestionAsync(cluster, places, cancellationToken);
                _logger.LogInformation("Suggested place {PlaceId} after {Visits} visits", place.Id, cluster.VisitCount);
                break;
        }

        if (place is not null)
        {
            cluster.PlaceId = place.Id;
            visit.PlaceId = place.Id;
        }

        await _places.SaveVisitAsync(visit, cluster, place);
    }

    private async Task<Place> CreateSuggestionAsync(LocationCluster cluster, IReadOnlyCollection<Place> places, CancellationToken cancellationToken)
    {
        var center = new GeoCoordinate(cluster.Latitude, cluster.Longitude);
        GeocodedAddress? address = null;
        try
        {
            address = await _geocoder.ReverseGeocodeAsync(center, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Reverse geocoding failed; using a generic name");
        }

        var number = places.Count(p => p.Source == PlaceSource.AutoDetected) + 1;
        return new Place
        {
            Id = Guid.NewGuid(),
            Name = PlaceLabelBuilder.BuildLabel(address) ?? string.Format(AppResources.PlaceAutoFallbackNameFormat, number),
            Address = PlaceLabelBuilder.BuildAddress(address),
            Latitude = center.Latitude,
            Longitude = center.Longitude,
            RadiusMeters = Math.Max(Place.DefaultRadiusMeters, _options.ClusterRadiusMeters),
            Source = PlaceSource.AutoDetected,
            Status = PlaceStatus.Suggested,
            VisitCount = cluster.VisitCount,
            LastVisitUtc = cluster.LastVisitUtc,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };
    }

    /// <summary>Counts the stay and moves the center to the average of all stays.</summary>
    private static void AddStay(LocationCluster cluster, DetectedStay stay)
    {
        var count = cluster.VisitCount;
        cluster.Latitude = ((cluster.Latitude * count) + stay.Center.Latitude) / (count + 1);
        cluster.Longitude = ((cluster.Longitude * count) + stay.Center.Longitude) / (count + 1);
        cluster.FirstVisitUtc = count == 0 || stay.ArrivedAtUtc < cluster.FirstVisitUtc ? stay.ArrivedAtUtc : cluster.FirstVisitUtc;
        cluster.LastVisitUtc = count == 0 ? stay.DepartedAtUtc : Max(cluster.LastVisitUtc, stay.DepartedAtUtc)!.Value;
        cluster.VisitCount = count + 1;
    }

    private static DateTime? Max(DateTime? current, DateTime candidate) =>
        current is { } value && value > candidate ? value : candidate;
}
