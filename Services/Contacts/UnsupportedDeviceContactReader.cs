namespace Erinnerfant.Services.Contacts;

/// <summary>
/// <see cref="IDeviceContactReader"/> for platforms the address book integration is not built for yet.
/// </summary>
public sealed class UnsupportedDeviceContactReader : IDeviceContactReader
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool HasAccess => false;

    /// <inheritdoc />
    public Task<IReadOnlyList<DeviceContact>> ReadContactsAsync(bool includeEmails = true, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DeviceContact>>(Array.Empty<DeviceContact>());
}
