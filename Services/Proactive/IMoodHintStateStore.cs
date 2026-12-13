using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Remembers the text variants of the mood hint (issue #90), so consecutive hints of a category differ. A variant is
/// only chosen when the day's card is prepared and is committed as the last used one once that card was delivered; runs
/// that prepare the card again before it is delivered, e.g. in the quiet hours, reuse the prepared variant.
/// </summary>
public interface IMoodHintStateStore
{
    /// <summary>Gets the index of the text variant last delivered for <paramref name="category"/>, or <c>null</c> if none was delivered yet.</summary>
    int? GetLastVariant(TamagotchiCategory category);

    /// <summary>Gets the day a variant was prepared for <paramref name="category"/> and not committed yet, or <c>null</c>.</summary>
    DateOnly? GetPreparedDay(TamagotchiCategory category);

    /// <summary>Gets the variant prepared for <paramref name="category"/> on <paramref name="day"/>, or <c>null</c> if none is prepared.</summary>
    int? GetPreparedVariant(TamagotchiCategory category, DateOnly day);

    /// <summary>Remembers the variant prepared for <paramref name="category"/> on <paramref name="day"/>.</summary>
    void SetPreparedVariant(TamagotchiCategory category, DateOnly day, int variant);

    /// <summary>Makes the variant prepared for <paramref name="category"/> on <paramref name="day"/> the last delivered one.</summary>
    void CommitPreparedVariant(TamagotchiCategory category, DateOnly day);
}
