using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Metrics;

/// <summary>The rounds of one age group and their mean score next to the expected band (issue #85).</summary>
/// <param name="Band">The age group and its provisional band.</param>
/// <param name="Rounds">The number of counted rounds played at an age of the group.</param>
/// <param name="AverageScore">The mean round score, or <c>null</c> without rounds.</param>
public sealed record AgeGroupComparison(AgeNormBand Band, int Rounds, double? AverageScore)
{
    /// <summary>Gets the actual mean relative to the band: -1 below, 0 inside, 1 above, <c>null</c> without rounds.</summary>
    public int? Position => AverageScore is not { } average ? null
        : average < Band.ExpectedLow ? -1
        : average > Band.ExpectedHigh ? 1
        : 0;
}

/// <summary>The age distribution of the counted rounds of a period (issue #85).</summary>
/// <param name="Groups">One entry per age group of <see cref="AgeNormCatalog"/>.</param>
/// <param name="UnknownRounds">Rounds without a known age, e.g. those recorded before the age was asked.</param>
public sealed record AgeComparisonReport(IReadOnlyList<AgeGroupComparison> Groups, int UnknownRounds)
{
    /// <summary>Gets a value indicating whether any round has a known age.</summary>
    public bool HasData => Groups.Any(g => g.Rounds > 0);

    /// <summary>Groups the completed, counted rounds by the player's age at the time of the round.</summary>
    public static AgeComparisonReport Summarize(IEnumerable<ScoreEntry> scores)
    {
        var counted = scores.Where(s => s.IsCompleted && !s.IsExcludedFromScoring).ToList();
        var groups = AgeNormCatalog.Bands.Select(band =>
        {
            var rounds = counted.Where(s => s.PlayerAgeYears is { } age && AgeNormCatalog.Find(age) == band).ToList();
            return new AgeGroupComparison(band, rounds.Count, rounds.Count == 0 ? null : Math.Round(rounds.Average(s => s.ScoreValue), 1));
        }).ToList();
        return new AgeComparisonReport(groups, counted.Count(s => s.PlayerAgeYears is null));
    }
}
