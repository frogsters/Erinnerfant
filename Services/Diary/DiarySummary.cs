namespace Erinnerfant.Services.Diary;

/// <summary>
/// The rule-based summary of one diary day: one natural sentence for the diary widget of the start page.
/// </summary>
/// <param name="Day">The summarized local day.</param>
/// <param name="Text">The summary sentence, or the calm message of a day without entries.</param>
/// <param name="EntryCount">The number of summarized entries.</param>
public sealed record DiarySummary(DateOnly Day, string Text, int EntryCount)
{
    /// <summary>Gets a value indicating whether the day has no entries.</summary>
    public bool IsEmpty => EntryCount == 0;
}
