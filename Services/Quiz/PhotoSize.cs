namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The pixel size of a photo, read from its header without decoding the picture.
/// </summary>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
public readonly record struct PhotoSize(int Width, int Height)
{
    /// <summary>
    /// The smallest side in pixels a photo needs for the picture puzzle: it is cut into up to a few dozen pieces that are
    /// shown large on the screen, so a smaller photo (such as a contact photo) would look blurry.
    /// </summary>
    public const int MinimumPuzzleSide = 800;

    /// <summary>Gets a value indicating whether both sides reach <see cref="MinimumPuzzleSide"/>.</summary>
    public bool IsLargeEnoughForPuzzle => Width >= MinimumPuzzleSide && Height >= MinimumPuzzleSide;
}
