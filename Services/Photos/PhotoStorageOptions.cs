namespace Erinnerfant.Services.Photos;

/// <summary>Where <see cref="FilePickedPhotoStore"/> keeps the picked photos.</summary>
/// <param name="Directory">The folder of the local copies, inside the app data folder.</param>
public sealed record PhotoStorageOptions(string Directory)
{
    /// <summary>The folder name of the picked photos below the app data folder.</summary>
    public const string DefaultFolderName = "own-photos";
}
