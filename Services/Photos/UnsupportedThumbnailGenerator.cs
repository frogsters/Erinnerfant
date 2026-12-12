namespace Erinnerfant.Services.Photos;

/// <summary>
/// <see cref="IThumbnailGenerator"/> of platforms without preview generation; tiles then show the originals.
/// </summary>
public sealed class UnsupportedThumbnailGenerator : IThumbnailGenerator
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task<bool> TryCreateAsync(string source, string targetPath, int maxSide, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
