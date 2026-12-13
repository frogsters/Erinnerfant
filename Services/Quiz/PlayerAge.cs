namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Age of a player from the exact date of birth (issues #85, #94): the age is the number of birthdays passed, so it is
/// right on the day too and at the borders of the age groups.
/// </summary>
public static class PlayerAge
{
    /// <summary>The oldest age accepted in setup.</summary>
    public const int MaximumAge = 120;

    /// <summary>The youngest age accepted in setup.</summary>
    public const int MinimumAge = 5;

    /// <summary>Gets the age in full years on <paramref name="today"/>, or <c>null</c> when the date is unknown or implausible.</summary>
    public static int? FromBirthDate(DateTime? birthDate, DateOnly today) =>
        birthDate is { } date && DateOnly.FromDateTime(date) is var born && IsPlausibleBirthDate(born, today) ? AgeOn(born, today) : null;

    /// <summary>Gets the full years between <paramref name="born"/> and <paramref name="today"/>.</summary>
    public static int AgeOn(DateOnly born, DateOnly today)
    {
        var age = today.Year - born.Year;
        return today < born.AddYears(age) ? age - 1 : age;
    }

    /// <summary>Gets a value indicating whether a date of birth is not in the future and gives an age between the limits.</summary>
    public static bool IsPlausibleBirthDate(DateOnly born, DateOnly today) =>
        born <= today && AgeOn(born, today) is >= MinimumAge and <= MaximumAge;

    /// <summary>Gets the earliest date of birth that is still plausible on <paramref name="today"/>.</summary>
    public static DateOnly EarliestBirthDate(DateOnly today) => today.AddYears(-(MaximumAge + 1)).AddDays(1);

    /// <summary>Gets the latest date of birth that is plausible on <paramref name="today"/>.</summary>
    public static DateOnly LatestBirthDate(DateOnly today) => today.AddYears(-MinimumAge);

    /// <summary>
    /// Gets the date the date picker starts on: the middle of the year given by an older installation, otherwise the
    /// middle of a year typical for a senior. It is only a starting point and must be confirmed by the user.
    /// </summary>
    public static DateOnly SuggestedBirthDate(int? legacyBirthYear, DateOnly today) =>
        new(legacyBirthYear is { } year && year >= EarliestBirthDate(today).Year && year <= LatestBirthDate(today).Year ? year : today.Year - 75, 7, 1);
}
