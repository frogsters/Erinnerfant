namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The broader age ranges a guest can pick on the "Wer spielt?" screen (issue #115): children and teenagers, adults
/// under 60, 60 to 79, and 80 and older. They are separate from the decade groups of the comparison
/// (<see cref="AgeGroups"/>), which stay unchanged. Guest rounds are not stored.
/// </summary>
public static class GuestAgeRanges
{
    /// <summary>Gets the guest ranges, youngest first.</summary>
    public static IReadOnlyList<AgeGroup> All { get; } =
    [
        new(0, 17),
        new(18, 59),
        new(60, 79),
        new(80, null)
    ];
}
