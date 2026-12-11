namespace Erinnerfant.Services.Photos;

/// <summary><see cref="IGalleryPermissionService"/> for platforms without gallery access.</summary>
public sealed class UnsupportedGalleryPermissionService : IGalleryPermissionService
{
    /// <inheritdoc />
    public bool HasAccess => false;

    /// <inheritdoc />
    public Task<bool> RequestAccessAsync() => Task.FromResult(false);
}
