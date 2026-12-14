using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// An appointment or calendar entry.
/// </summary>
public class Appointment
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the start date and time.</summary>
    public DateTime DateTime { get; set; }

    /// <summary>Gets or sets the title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the optional location.</summary>
    public string? Location { get; set; }

    /// <summary>Gets or sets a value indicating whether the entry lasts the whole day, so <see cref="DateTime"/> only carries the date (device calendar).</summary>
    public bool IsAllDay { get; set; }

    /// <summary>Gets or sets a value indicating whether the user confirmed the appointment.</summary>
    public bool IsConfirmed { get; set; }
}
