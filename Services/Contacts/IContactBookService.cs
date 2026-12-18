using Erinnerfant.Models;
using Erinnerfant.Services.Phone;

namespace Erinnerfant.Services.Contacts;

/// <summary>Outcome of saving or deleting a contact on the contacts page.</summary>
public enum ContactBookChangeStatus
{
    /// <summary>The change was written.</summary>
    Done,

    /// <summary>The entered contact is incomplete; see <see cref="ContactBookSaveResult.Error"/>.</summary>
    Invalid,

    /// <summary>A new contact, or an Erinnerfant contact, has no group.</summary>
    GroupMissing,

    /// <summary>The permission to change the address book was refused; nothing was written.</summary>
    PermissionDenied,

    /// <summary>The contact no longer exists.</summary>
    NotFound,

    /// <summary>The contact is the emergency contact of the help button and is only changed in the admin settings.</summary>
    Protected,

    /// <summary>Writing failed; the error is logged.</summary>
    Failed
}

/// <summary>A contact as entered on the contacts page.</summary>
/// <param name="DisplayName">The name.</param>
/// <param name="Numbers">The phone numbers; rows already stored keep their id.</param>
/// <param name="Group">The group; required for a new contact and for an Erinnerfant contact.</param>
public sealed record ContactBookDraft(string DisplayName, IReadOnlyList<PhonebookNumberDraft> Numbers, ContactGroup? Group);

/// <summary>A contact for the editor of the contacts page.</summary>
/// <param name="Contact">The entry of the address book.</param>
/// <param name="Group">The group if it is an Erinnerfant contact, otherwise <c>null</c>.</param>
public sealed record ContactBookContactDetails(PhonebookContactDetails Contact, ContactGroup? Group)
{
    /// <summary>Gets a value indicating whether it is an Erinnerfant contact, whose group cannot be removed here.</summary>
    public bool IsAppContact => Group is not null;
}

/// <summary>Result of <see cref="IContactBookService.SaveAsync"/>.</summary>
/// <param name="Status">The outcome.</param>
/// <param name="Error">What is wrong with the entered contact if <paramref name="Status"/> is <see cref="ContactBookChangeStatus.Invalid"/>.</param>
/// <param name="DeviceContactId">
/// The address book id of the contact; also set if only taking it over into Erinnerfant failed, so saving again changes the
/// entry instead of adding it twice.
/// </param>
public sealed record ContactBookSaveResult(
    ContactBookChangeStatus Status,
    PhonebookDraftError Error = PhonebookDraftError.None,
    string? DeviceContactId = null)
{
    /// <summary>Gets a value indicating whether the contact was saved.</summary>
    public bool Succeeded => Status == ContactBookChangeStatus.Done;
}

/// <summary>
/// The contacts page of the user (issue #119): the Erinnerfant contacts by group, the other address book entries if the admin
/// allows them, and adding, changing and deleting contacts in Erinnerfant and in the device address book together.
/// </summary>
public interface IContactBookService
{
    /// <summary>Raised, possibly on a background thread, after a contact was saved or deleted through this service.</summary>
    event EventHandler? Changed;

    /// <summary>Gets a value indicating whether the platform has an address book.</summary>
    bool IsAddressBookSupported { get; }

    /// <summary>Gets a value indicating whether contacts can be added, changed and deleted on this platform.</summary>
    bool CanEdit { get; }

    /// <summary>Gets a value indicating whether the address book may be read now.</summary>
    bool HasReadAccess { get; }

    /// <summary>Asks for the permission to read the address book. Never throws.</summary>
    Task<bool> RequestReadAccessAsync();

    /// <summary>Gets the contents of the contacts page.</summary>
    /// <param name="includeOthers">Whether the other address book entries are listed; they are not read otherwise.</param>
    /// <param name="refresh">Reads the address book again instead of using the entries read last.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    Task<ContactBookContents> GetAsync(bool includeOthers, bool refresh, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the Erinnerfant contacts by group from the database alone, without reading the address book (issue #146), so the
    /// contacts page can show them while the address book is still being read. A missing photo is not looked up there.
    /// </summary>
    Task<ContactBookContents> GetStoredAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads a contact for the editor. Never throws.</summary>
    /// <returns>The contact, or <c>null</c> if it does not exist or the address book cannot be read.</returns>
    Task<ContactBookContactDetails?> GetDetailsAsync(string deviceContactId);

    /// <summary>
    /// Adds a contact (<paramref name="deviceContactId"/> is <c>null</c>) or changes one. A new contact needs a group: it is
    /// written to the address book and stored as Erinnerfant contact in that group. Never throws.
    /// </summary>
    Task<ContactBookSaveResult> SaveAsync(string? deviceContactId, ContactBookDraft draft);

    /// <summary>
    /// Deletes a contact from the address book and, if it is one, from Erinnerfant; the emergency contact is refused. Never throws.
    /// </summary>
    Task<ContactBookChangeStatus> DeleteAsync(string deviceContactId);
}
