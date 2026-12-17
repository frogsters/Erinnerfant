namespace Erinnerfant.Services.Quiz;

/// <summary>
/// An age range of the comparison (issue #94) or of the guest choice (issue #115), e.g. 70–79 or 80 and older.
/// </summary>
/// <param name="MinAge">The youngest age of the group.</param>
/// <param name="MaxAge">The oldest age of the group, or <c>null</c> for the open top group.</param>
public sealed record AgeGroup(int MinAge, int? MaxAge)
{
    /// <summary>Gets the short label of the group, e.g. "70–79", "0–59" or "90+".</summary>
    public string Label => MaxAge is { } max ? $"{MinAge}–{max}" : $"{MinAge}+";

    /// <summary>Gets a value indicating whether an age belongs to the group.</summary>
    public bool Contains(int age) => age >= MinAge && (MaxAge is not { } max || age <= max);
}

/// <summary>The decade age groups of the comparison, kept in this one place; the guest choice has its own broader ranges (<see cref="GuestAgeRanges"/>, issue #115).</summary>
public static class AgeGroups
{
    /// <summary>Gets the groups, youngest first: under 60, 60–69, 70–79, 80–89 and 90 and older.</summary>
    public static IReadOnlyList<AgeGroup> All { get; } =
    [
        new(0, 59),
        new(60, 69),
        new(70, 79),
        new(80, 89),
        new(90, null)
    ];

    /// <summary>Gets the group of an age.</summary>
    public static AgeGroup For(int age) => All.First(g => g.Contains(age));
}
