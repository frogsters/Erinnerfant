namespace Erinnerfant.Services.Places;

/// <summary>A completed stay of at least <see cref="PlaceDetectionOptions.MinimumStay"/> found in raw positions.</summary>
/// <param name="Center">Average position of the stay.</param>
/// <param name="ArrivedAtUtc">Time of the first position of the stay.</param>
/// <param name="DepartedAtUtc">Time of the last position of the stay.</param>
public sealed record DetectedStay(GeoCoordinate Center, DateTime ArrivedAtUtc, DateTime DepartedAtUtc)
{
    /// <summary>Gets the length of the stay.</summary>
    public TimeSpan Duration => DepartedAtUtc - ArrivedAtUtc;
}

/// <summary>Result of <see cref="StayDetector.Detect"/>.</summary>
/// <param name="Stays">The completed stays, oldest first.</param>
/// <param name="PendingFromUtc">
/// Time of the first position that may still become part of a stay, from which the next run has to start;
/// <c>null</c> if no usable position is pending.
/// </param>
public sealed record StayDetectionResult(IReadOnlyList<DetectedStay> Stays, DateTime? PendingFromUtc);
