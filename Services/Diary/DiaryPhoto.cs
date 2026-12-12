namespace Erinnerfant.Services.Diary;

/// <summary>
/// An own photo shown in the diary.
/// </summary>
/// <param name="Source">The file path or content URI of the full-resolution photo.</param>
/// <param name="LocalTime">When the photo was taken or added, in the user's time zone.</param>
public sealed record DiaryPhoto(string Source, DateTime LocalTime)
{
    /// <summary>Gets the local day of the photo.</summary>
    public DateOnly Day => DateOnly.FromDateTime(LocalTime);
}
