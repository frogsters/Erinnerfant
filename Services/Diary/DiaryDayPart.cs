namespace Erinnerfant.Services.Diary;

/// <summary>
/// The time windows a day with many photos is split into, see <see cref="DiaryPhotoGrouper"/>.
/// </summary>
public enum DiaryDayPart
{
    /// <summary>Until noon ("Vormittag").</summary>
    Morning,

    /// <summary>From noon until 18:00 ("Nachmittag").</summary>
    Afternoon,

    /// <summary>From 18:00 ("Abend").</summary>
    Evening
}
