using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// A simple list such as a shopping or packing list.
/// </summary>
public class List
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the title shown to the user.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the kind of list.</summary>
    public ListType Type { get; set; }

    /// <summary>Gets or sets when the list was created (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Gets or sets the person who created the list; prepared for later sharing.</summary>
    public Guid CreatedByPersonId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the list is in use. Finished lists are set inactive
    /// and hidden instead of being deleted.
    /// </summary>
    [Indexed]
    public bool IsActive { get; set; } = true;
}
