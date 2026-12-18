namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Platform-specific read access to the device address book through the standard contacts API.
/// </summary>
public interface IDeviceContactReader
{
    /// <summary>Gets a value indicating whether the platform implementation can read the address book at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the address book may be read now, i.e. the permission is granted.</summary>
    bool HasAccess { get; }

    /// <summary>Reads all contacts with their phone numbers, e-mail address and photo URI.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The contacts; empty if the address book is unsupported or access is not granted.</returns>
    /// <exception cref="Exception">Reading failed, e.g. because the permission was withdrawn meanwhile.</exception>
    /// <param name="includeEmails">
    /// Reads the e-mail addresses too; only the admin sync stores them, so the phonebook skips that query (issue #146).
    /// </param>
    Task<IReadOnlyList<DeviceContact>> ReadContactsAsync(bool includeEmails = true, CancellationToken cancellationToken = default);
}
