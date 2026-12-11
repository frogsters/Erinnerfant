using Erinnerfant.Models;

namespace Erinnerfant.Services.Proactive;

/// <summary>What a producer needs to know about one run of the periodic worker.</summary>
/// <param name="NowUtc">The time of the run in UTC.</param>
/// <param name="Today">The current local day.</param>
/// <param name="RecentDeliveries">The hints delivered within the rotation window, oldest first.</param>
/// <param name="Settings">The current app settings, e.g. with the minimum call duration.</param>
public sealed record ProactiveContext(
    DateTime NowUtc,
    DateOnly Today,
    IReadOnlyList<ProactiveDelivery> RecentDeliveries,
    AppSettings Settings);
