using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Services.Metrics;

/// <summary>An expected range of one value, e.g. the round score of an age group (issue #94).</summary>
/// <param name="Low">The lower end of the expected range.</param>
/// <param name="High">The upper end of the expected range.</param>
public sealed record ExpectedRange(double Low, double High)
{
    /// <summary>Gets where a value lies: -1 below the range, 0 inside, 1 above.</summary>
    public int Position(double value) => value < Low ? -1 : value > High ? 1 : 0;
}

/// <summary>
/// The expected values of an age group (issues #85, #94) for the three cognitive values of a round.
/// </summary>
/// <param name="Group">The age group.</param>
/// <param name="Score">The expected round score on the scale 0–100.</param>
/// <param name="Accuracy">The expected share of correct answers or placed pieces, in percent.</param>
/// <param name="Time">The expected playing time relative to the level's reference time (1 = reference, lower is faster).</param>
public sealed record AgeNormBand(AgeGroup Group, ExpectedRange Score, ExpectedRange Accuracy, ExpectedRange Time);

/// <summary>
/// The expected values of the age groups of <see cref="AgeGroups"/>, kept in this one place (issues #85, #94).
/// </summary>
/// <remarks>
/// PROVISIONAL ESTIMATES: there is no source for these values yet. They only follow the general finding that processing
/// speed and working memory decline gradually with age (roughly 5–10 points per decade on a 0–100 scale in later life), so
/// the score and the accuracy fall and the playing time grows from group to group. They are not validated norms for these
/// games, the admin page labels them as estimates, and they must be confirmed or replaced before they are used for any judgement.
/// </remarks>
public static class AgeNormCatalog
{
    /// <summary>Gets the bands, youngest group first.</summary>
    public static IReadOnlyList<AgeNormBand> Bands { get; } =
    [
        new(AgeGroups.All[0], new(70, 90), new(88, 99), new(0.7, 1.1)),
        new(AgeGroups.All[1], new(65, 85), new(85, 98), new(0.8, 1.2)),
        new(AgeGroups.All[2], new(55, 80), new(80, 95), new(0.9, 1.4)),
        new(AgeGroups.All[3], new(45, 72), new(74, 92), new(1.0, 1.6)),
        new(AgeGroups.All[4], new(35, 65), new(65, 88), new(1.2, 1.9))
    ];

    /// <summary>Gets the band of an age group.</summary>
    public static AgeNormBand For(AgeGroup group) => Bands.First(b => b.Group == group);

    /// <summary>Gets the band of the group an age belongs to.</summary>
    public static AgeNormBand Find(int age) => For(AgeGroups.For(age));
}
