using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// One contact of the device address book kept locally, so the phone contacts show at once without reading the address
/// book again (issue #146). It is a cache only: the address book stays the source, and the cache is emptied when the
/// permission to read contacts is missing.
/// </summary>
public class PhonebookCacheEntry
{
    /// <summary>Gets or sets the lookup key of the contact in the address book.</summary>
    [PrimaryKey]
    public string LookupKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the row id of the contact, which the list of deleted contacts refers to.</summary>
    [Indexed]
    public long ContactId { get; set; }

    /// <summary>Gets or sets the display name.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Gets or sets the phone numbers as a JSON array of strings, in the order of the address book.</summary>
    public string PhoneNumbersJson { get; set; } = "[]";

    /// <summary>Gets or sets the URI of the contact photo thumbnail, or <c>null</c>.</summary>
    public string? PhotoUri { get; set; }
}

/// <summary>
/// The state of the phonebook cache (issue #146): a single row that tells whether the cache is complete and since when
/// changes of the address book still have to be read.
/// </summary>
public class PhonebookCacheState
{
    /// <summary>The id of the single row.</summary>
    public const int SingleRowId = 1;

    /// <summary>Gets or sets the id of the row; always <see cref="SingleRowId"/>.</summary>
    [PrimaryKey]
    public int Id { get; set; } = SingleRowId;

    /// <summary>Gets or sets a value indicating whether the cache holds a complete copy of the address book.</summary>
    public bool IsComplete { get; set; }

    /// <summary>Gets or sets the newest <c>CONTACT_LAST_UPDATED_TIMESTAMP</c> seen, in milliseconds.</summary>
    public long LastUpdatedTimestamp { get; set; }

    /// <summary>Gets or sets the device time at which the cache was last fully read or checked for deletions, in milliseconds.</summary>
    public long LastCheckedDeviceTime { get; set; }
}
