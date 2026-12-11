using Erinnerfant.Models;

namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Read-only summary of a <see cref="SocialContact"/> in the data pool, e.g. for questions about whom
/// the senior talked to.
/// </summary>
/// <param name="Id">The contact id, see <see cref="DataPoolEntry.RelatedContactId"/>.</param>
/// <param name="DisplayName">The name from the address book.</param>
/// <param name="Group">The social group, or <c>null</c> while unassigned.</param>
/// <param name="Importance">The internal importance rating; never shown as a number.</param>
/// <param name="IsActive">Whether the contact still exists in the address book.</param>
/// <param name="LastCalledAtUtc">The start of the latest conversation in UTC, or <c>null</c>.</param>
/// <param name="PhotoUri">URI of the contact photo, or <c>null</c>; quizzes such as the picture puzzle use it.</param>
public sealed record DataPoolContact(
    Guid Id,
    string DisplayName,
    ContactGroup? Group,
    ContactImportance Importance,
    bool IsActive,
    DateTime? LastCalledAtUtc,
    string? PhotoUri = null)
{
    /// <summary>Creates the summary of a stored contact.</summary>
    public static DataPoolContact FromContact(SocialContact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        return new DataPoolContact(contact.Id, contact.DisplayName, contact.Group, contact.Importance, contact.IsActive, contact.LastCalledAtUtc, contact.PhotoUri);
    }
}
