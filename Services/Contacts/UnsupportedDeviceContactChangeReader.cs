namespace Erinnerfant.Services.Contacts;

/// <summary><see cref="IDeviceContactChangeReader"/> for platforms without address book integration; reads nothing.</summary>
public sealed class UnsupportedDeviceContactChangeReader : IDeviceContactChangeReader
{
    /// <inheritdoc />
    public bool SupportsDelta => false;

    /// <inheritdoc />
    public Task<(IReadOnlyList<CachedDeviceContact> Contacts, long DeviceTime)> ReadAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<(IReadOnlyList<CachedDeviceContact>, long)>(([], 0));

    /// <inheritdoc />
    public Task<DeviceContactChanges> ReadChangesAsync(long sinceUpdatedTimestamp, long sinceDeletedTime, CancellationToken cancellationToken = default) =>
        Task.FromResult(new DeviceContactChanges([], [], 0));

    /// <inheritdoc />
    public IDisposable? ObserveChanges(Action onChanged) => null;
}
