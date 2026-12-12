using Erinnerfant.Models;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Pure rules which animals visit the elephant (issue #33): conversations with known contacts bring visitors, one for
/// the first and two from the second call; a happy elephant without calls still gets one. In the demo mode the visitors
/// come and go every <see cref="DemoModeTimings.VisitorCycle"/>.
/// </summary>
public static class SocialVisitorPolicy
{
    /// <summary>The most visitors on the horizon at once.</summary>
    public const int MaxVisitors = 2;

    private static readonly int[] DemoCounts = [0, 1, 2, 1];

    /// <summary>Gets the two animals of a landscape.</summary>
    public static IReadOnlyList<SocialVisitorKind> SpeciesOf(TamagotchiScene scene) => scene == TamagotchiScene.Desert
        ? [SocialVisitorKind.Meerkat, SocialVisitorKind.Fennec]
        : [SocialVisitorKind.Bird, SocialVisitorKind.Hedgehog];

    /// <summary>Gets the visitors shown now.</summary>
    /// <param name="status">The elephant's status, or <c>null</c> while unknown.</param>
    /// <param name="scene">The landscape.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="isDemoMode">Whether the visitors cycle quickly for a demonstration.</param>
    /// <param name="hasInvitation">Whether a visitor brings an invitation (issue #37); then at least one visitor comes.</param>
    public static IReadOnlyList<SocialVisitorKind> Resolve(
        TamagotchiStatus? status,
        TamagotchiScene scene,
        DateTimeOffset nowUtc,
        bool isDemoMode,
        bool hasInvitation = false)
    {
        if (status is null)
        {
            return [];
        }

        var species = SpeciesOf(scene);
        if (isDemoMode)
        {
            var phase = nowUtc.ToUnixTimeSeconds() / (long)DemoModeTimings.VisitorCycle.TotalSeconds;
            var count = DemoCounts[(int)(phase % DemoCounts.Length)];
            var first = (int)(phase / DemoCounts.Length % species.Count);
            return Pick(species, count, phase % DemoCounts.Length == 3 ? first + 1 : first);
        }

        var visitors = status.CallsCount >= 2 ? 2 : status.CallsCount == 1 ? 1 : status.Mood == TamagotchiMood.Happy ? 1 : 0;
        if (hasInvitation)
        {
            visitors = Math.Max(visitors, 1);
        }

        // A different first visitor every other day keeps the scene lively.
        return Pick(species, visitors, nowUtc.DayOfYear % species.Count);
    }

    private static IReadOnlyList<SocialVisitorKind> Pick(IReadOnlyList<SocialVisitorKind> species, int count, int first) =>
        Enumerable.Range(0, Math.Min(count, MaxVisitors)).Select(i => species[(first + i) % species.Count]).ToList();
}
