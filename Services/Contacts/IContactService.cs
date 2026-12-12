using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Admin management of the stored contacts: social group, importance rating and deletion for good.
/// </summary>
public interface IContactService
{
    /// <summary>Gets all contacts, active and inactive, ordered by name.</summary>
    Task<IReadOnlyList<SocialContact>> GetContactsAsync();

    /// <summary>Gets the phone numbers of all contacts, e.g. to search a large address book by number.</summary>
    Task<IReadOnlyList<ContactPhoneNumber>> GetAllPhoneNumbersAsync();

    /// <summary>Gets a contact with its phone numbers, or <c>null</c> if it does not exist.</summary>
    Task<SocialContactDetails?> GetContactAsync(Guid id);

    /// <summary>Assigns a contact to a social group, or removes it from its group for <c>null</c>.</summary>
    /// <exception cref="KeyNotFoundException">The contact does not exist.</exception>
    Task SetGroupAsync(Guid id, ContactGroup? group);

    /// <summary>Sets the internal importance rating of a contact.</summary>
    /// <exception cref="KeyNotFoundException">The contact does not exist.</exception>
    Task SetImportanceAsync(Guid id, ContactImportance importance);

    /// <summary>
    /// Deletes a contact with its group and rating for good. Meant for contacts no longer in the address
    /// book; an active contact would be imported again, without group and rating, by the next sync.
    /// </summary>
    Task DeleteContactAsync(Guid id);
}
