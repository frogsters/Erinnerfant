namespace Erinnerfant.Services.Photos;

/// <summary>
/// Keeps the own photos picked into Erinnerfant with the system photo picker as local copies, so they stay available
/// without any storage permission (issue #34).
/// </summary>
public interface IPickedPhotoStore
{
    /// <summary>Gets all picked photos.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<PhotoCandidate>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Copies picked photos into the app; screenshots are left out.</summary>
    /// <param name="files">The photos chosen in the picker.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<PhotoImportResult> ImportAsync(IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken = default);

    /// <summary>Removes all picked photos from the app; the originals on the device stay untouched.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task ClearAsync(CancellationToken cancellationToken = default);
}
