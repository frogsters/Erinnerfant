using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the <see cref="SocialContact"/>s and their <see cref="ContactPhoneNumber"/>s.
/// </summary>
public interface IContactRepository
{
    /// <summary>Gets all contacts, active and inactive, ordered by name.</summary>
    Task<IReadOnlyList<SocialContact>> GetContactsAsync();

    /// <summary>Gets a contact by id, or <c>null</c> if it does not exist.</summary>
    Task<SocialContact?> GetContactAsync(Guid id);

    /// <summary>Gets the contact of an address book entry, or <c>null</c> if it was never stored.</summary>
    /// <param name="deviceContactId">The stable id of the contact in the device address book.</param>
    Task<SocialContact?> GetContactByDeviceIdAsync(string deviceContactId);

    /// <summary>Gets the phone numbers of one contact.</summary>
    Task<IReadOnlyList<ContactPhoneNumber>> GetPhoneNumbersAsync(Guid contactId);

    /// <summary>Gets the phone numbers of all contacts.</summary>
    Task<IReadOnlyList<ContactPhoneNumber>> GetAllPhoneNumbersAsync();

    /// <summary>Gets the phone numbers whose <see cref="ContactPhoneNumber.MatchKey"/> is one of <paramref name="matchKeys"/>.</summary>
    Task<IReadOnlyList<ContactPhoneNumber>> FindPhoneNumbersAsync(IEnumerable<string> matchKeys);

    /// <summary>Inserts or updates a contact without touching its phone numbers.</summary>
    Task SaveContactAsync(SocialContact contact);

    /// <summary>
    /// Stores the result of an address book sync in one transaction: <paramref name="upserts"/> are inserted
    /// or updated and their phone numbers replaced, <paramref name="others"/> are updated without touching
    /// their phone numbers.
    /// </summary>
    Task ApplySyncAsync(IReadOnlyCollection<SocialContactDetails> upserts, IReadOnlyCollection<SocialContact> others);

    /// <summary>
    /// Moves <see cref="SocialContact.LastCalledAtUtc"/> of a contact forward to <paramref name="calledAtUtc"/>;
    /// atomic and never backwards, so importing an older call has no effect.
    /// </summary>
    /// <returns><c>true</c> if the contact was updated.</returns>
    Task<bool> UpdateLastCalledAsync(Guid contactId, DateTime calledAtUtc);

    /// <summary>Deletes a contact and its phone numbers for good.</summary>
    Task DeleteContactAsync(Guid id);
}
