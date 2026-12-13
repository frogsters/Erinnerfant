using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Services.Metrics;

/// <summary>The mean of one value of an age group next to its expected range (issue #94).</summary>
/// <param name="Actual">The mean of the value over the rounds of the period.</param>
/// <param name="Expected">The provisional expected range of the age group.</param>
public sealed record AgeValueComparison(double Actual, ExpectedRange Expected)
{
    /// <summary>Gets where the mean lies: -1 below the range, 0 inside, 1 above.</summary>
    public int Position => Expected.Position(Actual);
}

/// <summary>One age group with the means of its rounds for score, accuracy and time next to the provisional expected ranges.</summary>
/// <param name="Band">The age group and its expected values.</param>
/// <param name="Score">The mean round score, or <c>null</c> without rounds.</param>
/// <param name="Accuracy">The mean accuracy in percent, or <c>null</c> without rounds.</param>
/// <param name="Time">The mean playing time relative to the level's reference time, or <c>null</c> without a round that has one.</param>
public sealed record AgeGroupComparison(AgeNormBand Band, AgeValueComparison? Score, AgeValueComparison? Accuracy, AgeValueComparison? Time);

/// <summary>
/// The comparison of the main user's rounds in a period with the expected values of the age groups (issue #94): score,
/// accuracy and time, so every cognitive value can be compared directly. Only groups with rounds appear, and a round
/// without a known age never counts.
/// </summary>
/// <param name="Groups">One entry per age group that has at least one counted round, youngest first.</param>
public sealed record AgeComparisonReport(IReadOnlyList<AgeGroupComparison> Groups)
{
    /// <summary>Gets a value indicating whether any round has a known age.</summary>
    public bool HasData => Groups.Count > 0;

    /// <summary>Compares the completed, counted rounds with a known age with the expected values of the group of that age.</summary>
    /// <param name="scores">The rounds of the period.</param>
    public static AgeComparisonReport Summarize(IEnumerable<ScoreEntry> scores)
    {
        ArgumentNullException.ThrowIfNull(scores);
        var counted = scores.Where(s => s.IsCompleted && !s.IsExcludedFromScoring && s.PlayerAgeYears is not null).ToList();
        var groups = AgeNormCatalog.Bands
            .Select(band =>
            {
                var rounds = counted.Where(s => AgeGroups.For(s.PlayerAgeYears!.Value) == band.Group).ToList();
                return (Band: band, Rounds: rounds);
            })
            .Where(g => g.Rounds.Count > 0)
            .Select(g => new AgeGroupComparison(
                g.Band,
                Compare(g.Rounds.Select(r => r.ScoreValue), g.Band.Score),
                Compare(g.Rounds.Select(r => r.Accuracy * 100), g.Band.Accuracy),
                Compare(g.Rounds.Where(r => r.RelativeTime is not null).Select(r => r.RelativeTime!.Value), g.Band.Time)))
            .ToList();
        return new AgeComparisonReport(groups);
    }

    private static AgeValueComparison? Compare(IEnumerable<double> values, ExpectedRange expected)
    {
        var list = values.ToList();
        return list.Count == 0 ? null : new AgeValueComparison(Math.Round(list.Average(), 2), expected);
    }
}
