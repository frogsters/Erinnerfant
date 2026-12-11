namespace Erinnerfant.Services.DataPool;

/// <summary>
/// A period of whole local calendar days, from <see cref="From"/> to <see cref="To"/>, both inclusive.
/// </summary>
public readonly record struct DataPoolRange
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataPoolRange"/> struct.
    /// </summary>
    /// <param name="from">First day, inclusive.</param>
    /// <param name="to">Last day, inclusive; must not be before <paramref name="from"/>.</param>
    public DataPoolRange(DateOnly from, DateOnly to)
    {
        if (to < from)
        {
            throw new ArgumentOutOfRangeException(nameof(to), to, "The last day must not be before the first day.");
        }

        From = from;
        To = to;
    }

    /// <summary>Gets the first day, inclusive.</summary>
    public DateOnly From { get; }

    /// <summary>Gets the last day, inclusive.</summary>
    public DateOnly To { get; }

    /// <summary>Gets the local start of the first day.</summary>
    public DateTime StartLocal => From.ToDateTime(TimeOnly.MinValue);

    /// <summary>Gets the local start of the day after the last day, exclusive.</summary>
    public DateTime EndLocal => To.AddDays(1).ToDateTime(TimeOnly.MinValue);

    /// <summary>Creates a range of a single day.</summary>
    public static DataPoolRange ForDay(DateOnly day) => new(day, day);

    /// <summary>Gets a value indicating whether <paramref name="day"/> lies within the range.</summary>
    public bool Contains(DateOnly day) => day >= From && day <= To;

    /// <summary>Gets the start of the range in UTC for the given time zone.</summary>
    public DateTime GetStartUtc(TimeZoneInfo zone) => DataPoolTime.ToUtc(StartLocal, zone);

    /// <summary>Gets the exclusive end of the range in UTC for the given time zone.</summary>
    public DateTime GetEndUtc(TimeZoneInfo zone) => DataPoolTime.ToUtc(EndLocal, zone);
}
