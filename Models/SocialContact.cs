using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// A contact from the device address book together with the admin's social group and importance rating.
/// </summary>
/// <remarks>
/// A contact that disappears from the address book is only marked inactive, so its group and rating
/// survive if it comes back; only the admin deletes contacts for good. The phone numbers are stored
/// separately as <see cref="ContactPhoneNumber"/>s for fast matching of calls.
/// </remarks>
public class SocialContact
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the stable id of the contact in the device address book.</summary>
    [Indexed(Unique = true)]
    public string DeviceContactId { get; set; } = string.Empty;

    /// <summary>Gets or sets the display name from the address book.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Gets or sets the primary e-mail address, or <c>null</c>.</summary>
    public string? Email { get; set; }

    /// <summary>Gets or sets the URI of the contact photo in the address book, or <c>null</c>.</summary>
    public string? PhotoUri { get; set; }

    /// <summary>Gets or sets the social group, or <c>null</c> while the admin has not assigned one.</summary>
    [Indexed]
    public ContactGroup? Group { get; set; }

    /// <summary>Gets or sets the internal importance rating; defaults to <see cref="ContactImportance.Unmarked"/>.</summary>
    public ContactImportance Importance { get; set; } = ContactImportance.Unmarked;

    /// <summary>Gets or sets a value indicating whether the contact still exists in the address book.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Gets or sets the start of the latest conversation with the contact in UTC, or <c>null</c>.</summary>
    public DateTime? LastCalledAtUtc { get; set; }

    /// <summary>Gets or sets when the contact was first imported in UTC.</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Gets or sets when the contact was last changed in UTC.</summary>
    public DateTime UpdatedAtUtc { get; set; }
}
