namespace Erinnerfant.Services.Photos;

/// <summary>Where and how large <see cref="PhotoThumbnailService"/> writes the photo previews.</summary>
/// <param name="Directory">The folder of the previews, inside the app cache folder.</param>
/// <param name="MaxSide">The longest side of a preview in pixels; sharp on a full-width tile of a phone.</param>
public sealed record ThumbnailOptions(string Directory, int MaxSide = ThumbnailOptions.DefaultMaxSide)
{
    /// <summary>The folder name of the previews below the cache folder.</summary>
    public const string DefaultFolderName = "photo-thumbnails";

    /// <summary>The default longest side of a preview in pixels.</summary>
    public const int DefaultMaxSide = 480;
}
