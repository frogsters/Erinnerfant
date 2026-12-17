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

    /// <summary>Gets the contact of an address book entry with its phone numbers, or <c>null</c> if it was never stored.</summary>
    Task<SocialContactDetails?> GetContactByDeviceIdAsync(string deviceContactId);

    /// <summary>
    /// Takes over a change the user made to an address book entry on the contacts page (issue #119), without waiting for the
    /// next sync: an already stored contact gets the new name and numbers, and the group if one is given; an entry that was
    /// never stored is only added if a group is given, so it appears in that group at once.
    /// </summary>
    /// <param name="deviceContactId">The stable id of the entry in the device address book.</param>
    /// <param name="displayName">The name as written to the address book.</param>
    /// <param name="phoneNumbers">The numbers as written to the address book.</param>
    /// <param name="group">The group, or <c>null</c> to keep the stored one.</param>
    /// <returns>The stored contact, or <c>null</c> if nothing was stored.</returns>
    Task<SocialContact?> SaveFromAddressBookAsync(string deviceContactId, string displayName, IReadOnlyList<string> phoneNumbers, ContactGroup? group);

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
