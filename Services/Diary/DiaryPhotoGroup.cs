namespace Erinnerfant.Services.Diary;

/// <summary>
/// One photo tile of the diary: the photos of a day, or of one part of a day with many photos.
/// </summary>
/// <param name="Day">The local day.</param>
/// <param name="Part">The part of the day, or <c>null</c> if the tile covers the whole day.</param>
/// <param name="Photos">The visible photos in chronological order, at most <see cref="DiaryPhotoGrouper.MaxPhotosPerTile"/>.</param>
/// <param name="HiddenPhotoCount">The photos of the tile left out by the cap.</param>
public sealed record DiaryPhotoGroup(DateOnly Day, DiaryDayPart? Part, IReadOnlyList<DiaryPhoto> Photos, int HiddenPhotoCount)
{
    /// <summary>Gets the time of the first photo; orders the tile within the timeline.</summary>
    public DateTime FirstLocalTime => Photos.Count > 0 ? Photos[0].LocalTime : Day.ToDateTime(TimeOnly.MinValue);
}

/// <summary>
/// The photo tiles of a period and how much the caps left out.
/// </summary>
/// <param name="Groups">The visible tiles in chronological order, at most <see cref="DiaryPhotoGrouper.MaxVisibleTiles"/>.</param>
/// <param name="HiddenTileCount">The tiles left out because of the cap.</param>
/// <param name="HiddenPhotoCount">All photos not shown: those of hidden tiles and those beyond the cap of each tile.</param>
public sealed record DiaryPhotoGrouping(IReadOnlyList<DiaryPhotoGroup> Groups, int HiddenTileCount, int HiddenPhotoCount)
{
    /// <summary>Gets an empty grouping.</summary>
    public static DiaryPhotoGrouping Empty { get; } = new([], 0, 0);

    /// <summary>Gets a value indicating whether the "Mehr" hint is shown.</summary>
    public bool HasMore => HiddenPhotoCount > 0;
}
