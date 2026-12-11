namespace Erinnerfant.Services.Calls;

/// <summary>
/// <see cref="ICallPermissionService"/> for platforms without call log access.
/// </summary>
public sealed class UnsupportedCallPermissionService : ICallPermissionService
{
    /// <inheritdoc />
    public Task<bool> RequestAccessAsync() => Task.FromResult(false);
}
