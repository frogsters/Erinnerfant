using Erinnerfant.Services.Places;

namespace Erinnerfant.Services.Emergency;

/// <summary>The position sent with a help request.</summary>
/// <param name="Coordinate">The position.</param>
/// <param name="AccuracyMeters">Horizontal accuracy in meters, if known.</param>
/// <param name="TimestampUtc">When the position was measured.</param>
/// <param name="IsLastKnown">Whether this is the last known position instead of a fresh fix.</param>
public sealed record EmergencyLocation(GeoCoordinate Coordinate, double? AccuracyMeters, DateTimeOffset TimestampUtc, bool IsLastKnown);
