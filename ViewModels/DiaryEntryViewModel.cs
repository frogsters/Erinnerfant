namespace Erinnerfant.ViewModels;

/// <summary>
/// One read-only line of the diary timeline, e.g. "14:05 · Anruf von Mama · 3 Minuten".
/// </summary>
/// <param name="TimeText">The time of day, e.g. "14:05"; empty if the entry only knows its day.</param>
/// <param name="Glyph">The icon of the kind of entry.</param>
/// <param name="Text">The main text.</param>
/// <param name="Detail">The additional text, e.g. a location or duration; empty if none.</param>
/// <param name="AccessibleText">The complete line as read by screen readers.</param>
public sealed record DiaryEntryViewModel(string TimeText, string Glyph, string Text, string Detail, string AccessibleText)
{
    /// <summary>Gets a value indicating whether the time of day is shown.</summary>
    public bool HasTime => !string.IsNullOrEmpty(TimeText);

    /// <summary>Gets a value indicating whether <see cref="Detail"/> is shown.</summary>
    public bool HasDetail => !string.IsNullOrEmpty(Detail);
}
