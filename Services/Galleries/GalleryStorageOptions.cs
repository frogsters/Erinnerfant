namespace Erinnerfant.Services.Galleries;

/// <summary>Where <see cref="PhotoGalleryService"/> keeps durable local copies of gallery photos (issue #128).</summary>
/// <param name="Directory">The folder of local gallery photo copies, inside the app data folder.</param>
public sealed record GalleryStorageOptions(string Directory)
{
    /// <summary>The default folder name of curated gallery photos below the app data folder.</summary>
    public const string DefaultFolderName = "gallery-photos";
}
