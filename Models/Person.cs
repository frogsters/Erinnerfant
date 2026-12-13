using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// A person in the household (primary user or family member).
/// </summary>
public class Person
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the relationship to the primary user, e.g. "Tochter".</summary>
    public string? Relationship { get; set; }

    /// <summary>
    /// Gets or sets the date of birth (issue #94), required in setup for the primary user; <c>null</c> when unknown. Only the
    /// date counts, the time of day is ignored.
    /// </summary>
    public DateTime? BirthDate { get; set; }

    /// <summary>
    /// Gets or sets the year of birth an earlier version asked for (issue #85); it is no longer written. An installation that
    /// has only this value lacks the <see cref="BirthDate"/> and is sent to setup once to enter it.
    /// </summary>
    public int? BirthYear { get; set; }

    /// <summary>Gets or sets a value indicating whether this person is the app's primary user.</summary>
    public bool IsPrimaryUser { get; set; }

    /// <summary>Gets or sets the role in the two-tier security concept; defaults to <see cref="PersonRole.User"/>.</summary>
    public PersonRole Role { get; set; } = PersonRole.User;

    /// <summary>
    /// Gets or sets the path of the person's photo in the app data folder, or <c>null</c>; the "Wer spielt?" tile of the
    /// primary user shows it (issue #26).
    /// </summary>
    public string? PhotoPath { get; set; }
}
