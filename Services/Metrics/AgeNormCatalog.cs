namespace Erinnerfant.Services.Metrics;

/// <summary>
/// The expected score band of an age group (issue #85), on the 0–100 scale of a game round.
/// </summary>
/// <param name="MinAge">The youngest age of the group.</param>
/// <param name="MaxAge">The oldest age of the group, or <c>null</c> for the open top group.</param>
/// <param name="ExpectedLow">The lower end of the expected round score.</param>
/// <param name="ExpectedHigh">The upper end of the expected round score.</param>
public sealed record AgeNormBand(int MinAge, int? MaxAge, double ExpectedLow, double ExpectedHigh)
{
    /// <summary>Gets the label of the group, e.g. "70–79" or "90+".</summary>
    public string Label => MaxAge is { } max ? $"{MinAge}–{max}" : $"{MinAge}+";

    /// <summary>Gets a value indicating whether an age belongs to the group.</summary>
    public bool Contains(int age) => age >= MinAge && (MaxAge is not { } max || age <= max);
}

/// <summary>
/// The age groups and their expected score bands (issue #85), kept in this one place.
/// </summary>
/// <remarks>
/// PROVISIONAL: the bands are inspired by the general finding that processing speed and working memory decline gradually
/// with age (roughly 5–10 points per decade on a 0–100 scale in later life). They are not validated norms for these games
/// and must be confirmed or replaced before they are used for any judgement.
/// </remarks>
public static class AgeNormCatalog
{
    /// <summary>Gets the age groups, youngest first.</summary>
    public static IReadOnlyList<AgeNormBand> Bands { get; } =
    [
        new(0, 59, 70, 90),
        new(60, 69, 65, 85),
        new(70, 79, 55, 80),
        new(80, 89, 45, 72),
        new(90, null, 35, 65)
    ];

    /// <summary>Gets the group of an age.</summary>
    public static AgeNormBand Find(int age) => Bands.First(b => b.Contains(age) || b.MaxAge is null);
}
