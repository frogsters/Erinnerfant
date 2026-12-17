namespace Erinnerfant.Services.Contacts;

/// <summary>
/// <see cref="IContactPermissionService"/> for platforms without address book integration.
/// </summary>
public sealed class UnsupportedContactPermissionService : IContactPermissionService
{
    /// <inheritdoc />
    public Task<bool> RequestAccessAsync() => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> RequestWriteAccessAsync() => Task.FromResult(false);
}
