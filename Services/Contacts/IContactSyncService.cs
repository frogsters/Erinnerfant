namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Brings the stored <see cref="Models.SocialContact"/>s in line with the device address book.
/// </summary>
public interface IContactSyncService
{
    /// <summary>Gets a value indicating whether the platform can read the address book.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the address book may be read now.</summary>
    bool HasAccess { get; }

    /// <summary>
    /// Imports new contacts, updates changed ones, marks contacts missing from the address book inactive
    /// and reactivates returning ones; groups and ratings are always kept.
    /// </summary>
    /// <param name="cancellationToken">Cancels reading the address book.</param>
    Task<ContactSyncResult> SyncAsync(CancellationToken cancellationToken = default);
}
