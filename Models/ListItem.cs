using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// An entry of a <see cref="List"/>.
/// </summary>
public class ListItem
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the list this entry belongs to.</summary>
    [Indexed]
    public Guid ListId { get; set; }

    /// <summary>Gets or sets the entry text.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the entry has been checked off.</summary>
    public bool IsChecked { get; set; }

    /// <summary>Gets or sets when the entry was checked off (UTC); <c>null</c> while unchecked.</summary>
    public DateTime? CheckedAt { get; set; }

    /// <summary>Gets or sets the position within the list, ascending.</summary>
    public int SortOrder { get; set; }
}
