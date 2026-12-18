using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Tests;

/// <summary>Address book with settable contacts and access.</summary>
internal sealed class FakeDeviceContactReader : IDeviceContactReader
{
    public bool IsSupported { get; set; } = true;

    public bool HasAccess { get; set; } = true;

    public bool ThrowOnRead { get; set; }

    public List<DeviceContact> Contacts { get; } = new();

    public int ReadCount { get; private set; }

    public Task<IReadOnlyList<DeviceContact>> ReadContactsAsync(bool includeEmails = true, CancellationToken cancellationToken = default)
    {
        ReadCount++;
        if (ThrowOnRead)
        {
            throw new InvalidOperationException("Address book unavailable.");
        }

        return Task.FromResult<IReadOnlyList<DeviceContact>>(Contacts.ToList());
    }
}
