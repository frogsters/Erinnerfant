namespace Erinnerfant.ViewModels;

/// <summary>
/// The day shown by a diary view: never in the future, and following the date across midnight while today
/// is shown. Shared by the diary timeline and the diary widget of the start page.
/// </summary>
public sealed class DiaryDayCursor
{
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryDayCursor"/> class on today.
    /// </summary>
    public DiaryDayCursor(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        Day = Today;
    }

    /// <summary>Gets the current local day.</summary>
    public DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>Gets the shown day.</summary>
    public DateOnly Day { get; private set; }

    /// <summary>Gets a value indicating whether the shown day moves on to the new day after midnight.</summary>
    public bool FollowsToday { get; private set; } = true;

    /// <summary>Gets a value indicating whether today is shown.</summary>
    public bool IsToday => Day >= Today;

    /// <summary>Moves a cursor left on today to the current day, e.g. after midnight, and returns the shown day.</summary>
    public DateOnly Refresh()
    {
        if (FollowsToday)
        {
            Day = Today;
        }

        return Day;
    }

    /// <summary>Shows <paramref name="day"/>, clamped to today, and returns the shown day.</summary>
    public DateOnly Select(DateOnly day)
    {
        var today = Today;
        Day = day > today ? today : day;
        FollowsToday = Day == today;
        return Day;
    }

    /// <summary>Shows the day before and returns it.</summary>
    public DateOnly Previous() => Select(Day.AddDays(-1));

    /// <summary>Shows the day after, never beyond today, and returns the shown day.</summary>
    public DateOnly Next() => Select(Day.AddDays(1));
}
