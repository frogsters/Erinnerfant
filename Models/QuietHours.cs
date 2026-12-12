namespace Erinnerfant.Models;

/// <summary>Preset quiet hours in which Erinnerfant stays silent (issue #37).</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum QuietHoursPreset
{
    /// <summary>From 21:00 to 08:00, the calm default.</summary>
    Standard = 0,

    /// <summary>From 20:00 to 08:00, for early sleepers.</summary>
    Early = 1,

    /// <summary>From 22:00 to 07:30, for people who stay up late.</summary>
    Late = 2
}

/// <summary>A span of local time in which no hints, check-ins or greetings sound; it may run past midnight.</summary>
/// <param name="Start">The first quiet local time.</param>
/// <param name="End">The first local time that is no longer quiet.</param>
public readonly record struct QuietHours(TimeOnly Start, TimeOnly End)
{
    /// <summary>Gets the default quiet hours from 21:00 to 08:00.</summary>
    public static QuietHours Standard { get; } = new(new TimeOnly(21, 0), new TimeOnly(8, 0));

    /// <summary>Gets the quiet hours of a preset; unknown values fall back to <see cref="Standard"/>.</summary>
    public static QuietHours For(QuietHoursPreset preset) => preset switch
    {
        QuietHoursPreset.Early => new(new TimeOnly(20, 0), new TimeOnly(8, 0)),
        QuietHoursPreset.Late => new(new TimeOnly(22, 0), new TimeOnly(7, 30)),
        _ => Standard
    };

    /// <summary>Gets a value indicating whether <paramref name="localTime"/> is quiet; the start is quiet, the end is not.</summary>
    public bool Contains(TimeOnly localTime) => Start <= End
        ? localTime >= Start && localTime < End
        : localTime >= Start || localTime < End;
}
