namespace Erinnerfant.Services.Diary;

/// <summary>
/// Density rule of the diary photo tiles: a day with few photos forms one tile; a day with at least
/// <see cref="SplitThreshold"/> photos is split into the three windows morning, afternoon and evening. At most
/// <see cref="MaxVisibleTiles"/> tiles of <see cref="MaxPhotosPerTile"/> photos are shown; the newest tiles win, and
/// everything left out is counted for the "Mehr" hint.
/// </summary>
public static class DiaryPhotoGrouper
{
    /// <summary>Photos of one day from which the day is split into three windows.</summary>
    public const int SplitThreshold = 6;

    /// <summary>Most tiles shown for one view.</summary>
    public const int MaxVisibleTiles = 9;

    /// <summary>Most photos swiped through in one tile.</summary>
    public const int MaxPhotosPerTile = 9;

    /// <summary>Hour at which the afternoon starts.</summary>
    public const int AfternoonStartHour = 12;

    /// <summary>Hour at which the evening starts.</summary>
    public const int EveningStartHour = 18;

    /// <summary>Gets the part of the day <paramref name="localTime"/> falls into.</summary>
    public static DiaryDayPart GetDayPart(DateTime localTime) => localTime.Hour switch
    {
        < AfternoonStartHour => DiaryDayPart.Morning,
        < EveningStartHour => DiaryDayPart.Afternoon,
        _ => DiaryDayPart.Evening
    };

    /// <summary>Groups <paramref name="photos"/> into tiles by the density rule.</summary>
    /// <param name="photos">The photos of the period in any order; duplicates of a source are shown once.</param>
    public static DiaryPhotoGrouping Group(IEnumerable<DiaryPhoto> photos)
    {
        ArgumentNullException.ThrowIfNull(photos);

        var groups = new List<DiaryPhotoGroup>();
        var cappedPhotos = 0;
        var ordered = photos
            .DistinctBy(p => p.Source, StringComparer.Ordinal)
            .OrderBy(p => p.LocalTime)
            .GroupBy(p => p.Day);
        foreach (var day in ordered)
        {
            var dayPhotos = day.ToList();
            var tiles = dayPhotos.Count >= SplitThreshold
                ? dayPhotos.GroupBy(p => GetDayPart(p.LocalTime)).Select(g => ((DiaryDayPart?)g.Key, g.ToList()))
                : [((DiaryDayPart?)null, dayPhotos)];
            foreach (var (part, tilePhotos) in tiles)
            {
                var hidden = Math.Max(0, tilePhotos.Count - MaxPhotosPerTile);
                cappedPhotos += hidden;
                groups.Add(new DiaryPhotoGroup(day.Key, part, tilePhotos.Take(MaxPhotosPerTile).ToList(), hidden));
            }
        }

        if (groups.Count <= MaxVisibleTiles)
        {
            return groups.Count == 0 ? DiaryPhotoGrouping.Empty : new DiaryPhotoGrouping(groups, 0, cappedPhotos);
        }

        var hiddenTiles = groups.Take(groups.Count - MaxVisibleTiles).ToList();
        var hiddenPhotos = hiddenTiles.Sum(g => g.Photos.Count);
        return new DiaryPhotoGrouping(groups.Skip(hiddenTiles.Count).ToList(), hiddenTiles.Count, cappedPhotos + hiddenPhotos);
    }
}
