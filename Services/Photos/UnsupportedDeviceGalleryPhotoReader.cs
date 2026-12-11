namespace Erinnerfant.Services.Photos;

/// <summary><see cref="IDeviceGalleryPhotoReader"/> for platforms without gallery access: it never reads anything.</summary>
public sealed class UnsupportedDeviceGalleryPhotoReader : IDeviceGalleryPhotoReader
{
    /// <inheritdoc />
    public bool HasAccess => false;

    /// <inheritdoc />
    public Task<IReadOnlyList<PhotoCandidate>> ReadNewestAsync(int? limit, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PhotoCandidate>>([]);
}
