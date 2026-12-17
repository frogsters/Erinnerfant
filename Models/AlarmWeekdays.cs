namespace Erinnerfant.Models;

/// <summary>
/// The weekdays an <see cref="Alarm"/> repeats on; <see cref="None"/> rings once.
/// </summary>
[Flags]
public enum AlarmWeekdays
{
    /// <summary>No repetition: the alarm rings once and then switches itself off.</summary>
    None = 0,

    /// <summary>Monday.</summary>
    Monday = 1 << 0,

    /// <summary>Tuesday.</summary>
    Tuesday = 1 << 1,

    /// <summary>Wednesday.</summary>
    Wednesday = 1 << 2,

    /// <summary>Thursday.</summary>
    Thursday = 1 << 3,

    /// <summary>Friday.</summary>
    Friday = 1 << 4,

    /// <summary>Saturday.</summary>
    Saturday = 1 << 5,

    /// <summary>Sunday.</summary>
    Sunday = 1 << 6,

    /// <summary>Monday to Friday.</summary>
    Workdays = Monday | Tuesday | Wednesday | Thursday | Friday,

    /// <summary>Every day.</summary>
    Daily = Workdays | Saturday | Sunday
}
