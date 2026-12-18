namespace Erinnerfant.Services.Contacts;

/// <summary>One contact as read for the phonebook cache (issue #146), with the ids the delta sync needs.</summary>
/// <param name="Contact">The contact.</param>
/// <param name="ContactId">The row id of the contact, which the list of deleted contacts refers to.</param>
/// <param name="LastUpdatedTimestamp">The <c>CONTACT_LAST_UPDATED_TIMESTAMP</c> of the contact, in milliseconds.</param>
public sealed record CachedDeviceContact(DeviceContact Contact, long ContactId, long LastUpdatedTimestamp);

/// <summary>The result of reading the changes of the address book since the cache was last updated (issue #146).</summary>
/// <param name="Changed">Contacts added or changed since then, with their current numbers and photo.</param>
/// <param name="DeletedContactIds">Row ids of contacts deleted since then.</param>
/// <param name="DeviceTime">The device time at the start of the read, in milliseconds.</param>
public sealed record DeviceContactChanges(
    IReadOnlyList<CachedDeviceContact> Changed,
    IReadOnlyList<long> DeletedContactIds,
    long DeviceTime);
