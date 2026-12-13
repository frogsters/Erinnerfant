namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Age of a player from a year of birth (issue #85). Only the year is asked, so the age is the age reached in the
/// current calendar year and may be one year too high before the birthday.
/// </summary>
public static class PlayerAge
{
    /// <summary>The oldest age accepted in setup.</summary>
    public const int MaximumAge = 120;

    /// <summary>The youngest age accepted in setup.</summary>
    public const int MinimumAge = 5;

    /// <summary>Gets the age in years reached in the year of <paramref name="today"/>, or <c>null</c> when unknown.</summary>
    public static int? FromBirthYear(int? birthYear, DateOnly today) =>
        birthYear is { } year && IsPlausibleBirthYear(year, today) ? today.Year - year : null;

    /// <summary>Gets a value indicating whether a year of birth gives an age between the limits.</summary>
    public static bool IsPlausibleBirthYear(int birthYear, DateOnly today) =>
        today.Year - birthYear is >= MinimumAge and <= MaximumAge;
}
