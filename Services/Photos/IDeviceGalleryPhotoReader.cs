namespace Erinnerfant.Services.Photos;

/// <summary>
/// Reads the newest photos of the device gallery, e.g. the Android <c>MediaStore</c> (issue #34). Reading needs the
/// optional photo permission; without it nothing is read and the app keeps working with the picked photos.
/// </summary>
public interface IDeviceGalleryPhotoReader
{
    /// <summary>Gets a value indicating whether the gallery may be read.</summary>
    bool HasAccess { get; }

    /// <summary>Reads the newest photos, leaving out screenshots before the <paramref name="limit"/> is applied.</summary>
    /// <param name="limit">The most photos to read, or <c>null</c> for all.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The photos, newest first; empty without access.</returns>
    Task<IReadOnlyList<PhotoCandidate>> ReadNewestAsync(int? limit, CancellationToken cancellationToken = default);
}
