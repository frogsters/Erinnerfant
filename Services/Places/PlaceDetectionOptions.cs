namespace Erinnerfant.Services.Places;

/// <summary>
/// Thresholds of the stay detection and the automatic place suggestions.
/// </summary>
public sealed record PlaceDetectionOptions
{
    /// <summary>Gets the shortest time at one location that counts as a stay.</summary>
    public TimeSpan MinimumStay { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>Gets the radius in meters around the center of a stay within which positions belong to it.</summary>
    public double StayRadiusMeters { get; init; } = 100;

    /// <summary>Gets the distance in meters within which a stay is counted for an existing cluster.</summary>
    public double ClusterRadiusMeters { get; init; } = 100;

    /// <summary>Gets the visit of a cluster from which a place is suggested.</summary>
    public int SuggestionVisitCount { get; init; } = 3;

    /// <summary>Gets the worst accuracy in meters of a position used for stays; less precise positions are ignored.</summary>
    public double MaxAccuracyMeters { get; init; } = 100;

    /// <summary>Gets the most raw positions checked for stays in one run.</summary>
    public int MaxSamplesPerRun { get; init; } = 5_000;
}
