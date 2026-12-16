namespace Erinnerfant.Services.Photos;

/// <summary>
/// Adds photos that other apps share with Erinnerfant ("Teilen → Erinnerfant") to the own-photo pool (issue #105).
/// Adding photos is a caregiver task, so shared photos are only imported while the caregiver tier is unlocked;
/// otherwise they wait until it is unlocked and are dropped when the app goes to the background.
/// </summary>
public interface ISharedPhotoImportService
{
    /// <summary>Raised after waiting photos were imported because the caregiver tier was unlocked.</summary>
    event EventHandler<PhotoImportResult>? DeferredImportCompleted;

    /// <summary>Imports <paramref name="files"/> now, or keeps them until the caregiver tier is unlocked.</summary>
    /// <param name="files">The shared photos.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<SharedPhotoOffer> OfferAsync(IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken = default);

    /// <summary>Drops photos that still wait for the caregiver tier.</summary>
    void DiscardWaiting();
}
