namespace Erinnerfant.Services.Phone;

/// <summary>
/// Platform-specific write access to the device address book for the phonebook of the phone page (issue #97); requires
/// the permission to change contacts.
/// </summary>
public interface IDeviceContactWriter
{
    /// <summary>Gets a value indicating whether the platform can change the address book at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the address book may be changed now, i.e. the permission is granted.</summary>
    bool HasWriteAccess { get; }

    /// <summary>Reads the name and the phone numbers of one contact with the ids of their rows.</summary>
    /// <param name="contactId">Lookup key of the contact.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The contact, or <c>null</c> if it no longer exists.</returns>
    /// <exception cref="Exception">Reading failed.</exception>
    Task<PhonebookContactDetails?> ReadDetailsAsync(string contactId, CancellationToken cancellationToken = default);

    /// <summary>Adds a contact on the device itself, not to a synced account.</summary>
    /// <param name="displayName">The name.</param>
    /// <param name="numbers">The phone numbers, saved as mobile numbers.</param>
    /// <param name="cancellationToken">Cancels the operation before it is written.</param>
    /// <returns>The lookup key of the new contact.</returns>
    /// <exception cref="Exception">Writing failed.</exception>
    Task<string> CreateAsync(string displayName, IReadOnlyList<string> numbers, CancellationToken cancellationToken = default);

    /// <summary>Writes the changes of <paramref name="plan"/> in one batch.</summary>
    /// <param name="contactId">Lookup key of the contact.</param>
    /// <param name="plan">The changes; see <see cref="PhonebookEditPlan.Create"/>.</param>
    /// <param name="cancellationToken">Cancels the operation before it is written.</param>
    /// <exception cref="Exception">Writing failed, e.g. because the contact belongs to a read-only account.</exception>
    Task ApplyAsync(string contactId, PhonebookEditPlan plan, CancellationToken cancellationToken = default);

    /// <summary>Deletes a contact with all its entries from the address book.</summary>
    /// <param name="contactId">Lookup key of the contact.</param>
    /// <param name="cancellationToken">Cancels the operation before it is written.</param>
    /// <returns><c>true</c> if the contact was deleted, <c>false</c> if it no longer existed.</returns>
    /// <exception cref="Exception">Deleting failed.</exception>
    Task<bool> DeleteAsync(string contactId, CancellationToken cancellationToken = default);
}

/// <summary><see cref="IDeviceContactWriter"/> of platforms without an address book integration.</summary>
public sealed class UnsupportedDeviceContactWriter : IDeviceContactWriter
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool HasWriteAccess => false;

    /// <inheritdoc />
    public Task<PhonebookContactDetails?> ReadDetailsAsync(string contactId, CancellationToken cancellationToken = default) =>
        Task.FromResult<PhonebookContactDetails?>(null);

    /// <inheritdoc />
    public Task<string> CreateAsync(string displayName, IReadOnlyList<string> numbers, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The address book cannot be changed on this platform.");

    /// <inheritdoc />
    public Task ApplyAsync(string contactId, PhonebookEditPlan plan, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The address book cannot be changed on this platform.");

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string contactId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The address book cannot be changed on this platform.");
}
