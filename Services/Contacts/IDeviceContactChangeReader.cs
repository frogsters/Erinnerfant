namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Reads the device address book for the phonebook cache (issue #146): all contacts at once, or only those changed or
/// deleted since the last read. Never reads e-mail addresses.
/// </summary>
public interface IDeviceContactChangeReader
{
    /// <summary>Gets a value indicating whether the platform can read changes and deletions since a point in time.</summary>
    bool SupportsDelta { get; }

    /// <summary>Reads every contact with its ids. Runs off the UI thread.</summary>
    /// <returns>The contacts and the device time at the start of the read, in milliseconds.</returns>
    Task<(IReadOnlyList<CachedDeviceContact> Contacts, long DeviceTime)> ReadAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads the contacts changed after <paramref name="sinceUpdatedTimestamp"/> and the contacts deleted after <paramref name="sinceDeletedTime"/>.</summary>
    Task<DeviceContactChanges> ReadChangesAsync(long sinceUpdatedTimestamp, long sinceDeletedTime, CancellationToken cancellationToken = default);

    /// <summary>Starts watching the address book for changes. Never throws.</summary>
    /// <param name="onChanged">Called, possibly on a background thread, when the address book changed.</param>
    /// <returns>A token that stops watching when disposed, or <c>null</c> if watching is not supported.</returns>
    IDisposable? ObserveChanges(Action onChanged);
}
