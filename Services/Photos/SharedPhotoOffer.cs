namespace Erinnerfant.Services.Photos;

/// <summary>What happened to photos shared with Erinnerfant from another app (issue #105).</summary>
public enum SharedPhotoStatus
{
    /// <summary>The photos were passed to the photo store.</summary>
    Imported,

    /// <summary>The photos wait until the caregiver tier is unlocked.</summary>
    WaitingForCaregiver,

    /// <summary>No photo was shared.</summary>
    NothingShared,
}

/// <summary>The outcome of offering shared photos to the photo pool.</summary>
/// <param name="Status">Whether the photos were imported, wait for the caregiver or were missing.</param>
/// <param name="Import">The import result when <paramref name="Status"/> is <see cref="SharedPhotoStatus.Imported"/>.</param>
public sealed record SharedPhotoOffer(SharedPhotoStatus Status, PhotoImportResult? Import);
