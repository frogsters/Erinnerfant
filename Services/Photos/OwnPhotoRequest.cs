namespace Erinnerfant.Services.Photos;

/// <summary>What a game or widget asks the photo pool for when it needs own photos.</summary>
/// <param name="Count">The most photos wanted.</param>
/// <param name="MinimumSide">
/// The smallest width and height in pixels a photo needs, e.g. <c>PhotoSize.MinimumPuzzleSide</c>; 0 accepts any size.
/// </param>
/// <param name="FillWithPlaceholders">Whether bundled placeholder scenes fill in when too few own photos qualify.</param>
public sealed record OwnPhotoRequest(int Count, int MinimumSide = 0, bool FillWithPlaceholders = true);
