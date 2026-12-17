namespace Erinnerfant.Services.Phone;

/// <summary>Outcome of saving or deleting a phonebook contact.</summary>
public enum PhonebookChangeStatus
{
    /// <summary>The change was written.</summary>
    Done,

    /// <summary>The entered contact is incomplete; see <see cref="PhonebookSaveResult.Error"/>.</summary>
    Invalid,

    /// <summary>The permission to change contacts was refused.</summary>
    PermissionDenied,

    /// <summary>The contact no longer exists.</summary>
    NotFound,

    /// <summary>Writing failed; the error is logged.</summary>
    Failed
}

/// <summary>Result of <see cref="IPhonebookService.SaveAsync"/>.</summary>
/// <param name="Status">The outcome.</param>
/// <param name="Error">What is wrong with the entered contact if <paramref name="Status"/> is <see cref="PhonebookChangeStatus.Invalid"/>.</param>
/// <param name="ContactId">Lookup key of the saved contact.</param>
public sealed record PhonebookSaveResult(
    PhonebookChangeStatus Status,
    PhonebookDraftError Error = PhonebookDraftError.None,
    string? ContactId = null)
{
    /// <summary>Gets a value indicating whether the contact was saved.</summary>
    public bool Succeeded => Status == PhonebookChangeStatus.Done;
}

/// <summary>
/// The phonebook of the phone page (issue #97): the contacts of the device address book with at least one phone number,
/// which the user may add, change and delete without the admin PIN.
/// </summary>
public interface IPhonebookService
{
    /// <summary>Raised, possibly on a background thread, after the phonebook changed through this service.</summary>
    event EventHandler? Changed;

    /// <summary>Gets a value indicating whether the platform has an address book.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether contacts can be added, changed and deleted on this platform.</summary>
    bool CanEdit { get; }

    /// <summary>Gets a value indicating whether the address book may be read now.</summary>
    bool HasReadAccess { get; }

    /// <summary>Asks for the permission to read the address book. Never throws.</summary>
    /// <returns><c>true</c> if the address book may be read afterwards.</returns>
    Task<bool> RequestReadAccessAsync();

    /// <summary>Gets the contacts with phone numbers ordered by name, from the cache unless <paramref name="refresh"/> is set.</summary>
    /// <param name="refresh">Reads the address book again, e.g. when the phone page appears.</param>
    /// <param name="cancellationToken">Cancels reading.</param>
    /// <returns>The contacts; empty without the permission.</returns>
    /// <exception cref="Exception">Reading the address book failed.</exception>
    Task<IReadOnlyList<PhonebookEntry>> GetEntriesAsync(bool refresh = false, CancellationToken cancellationToken = default);

    /// <summary>Finds the contact of a phone number among the contacts read last; never reads the address book itself.</summary>
    /// <returns>The contact, or <c>null</c> if the number is unknown or nothing was read yet.</returns>
    PhonebookEntry? FindByNumber(string? phoneNumber);

    /// <summary>Reads a contact for the editor. Never throws.</summary>
    /// <returns>The contact, or <c>null</c> if it does not exist or reading failed.</returns>
    Task<PhonebookContactDetails?> GetDetailsAsync(string contactId);

    /// <summary>
    /// Adds a contact (<paramref name="contactId"/> is <c>null</c>) or changes an existing one, asking for the permission
    /// to change contacts first if needed. Never throws.
    /// </summary>
    Task<PhonebookSaveResult> SaveAsync(string? contactId, PhonebookContactDraft draft);

    /// <summary>Deletes a contact from the address book, asking for the permission first if needed. Never throws.</summary>
    Task<PhonebookChangeStatus> DeleteAsync(string contactId);
}
