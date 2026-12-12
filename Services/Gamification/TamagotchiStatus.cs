namespace Erinnerfant.Services.Gamification;

/// <summary>The elephant's mood and what fed it within the window (issue #31).</summary>
/// <param name="Mood">The resulting mood.</param>
/// <param name="FulfillmentRatio">Average fill of the available activities, from 0 to 1.</param>
/// <param name="Activity">The counted activity.</param>
/// <param name="Categories">The fill of each activity, in the order of <see cref="TamagotchiCategory"/>.</param>
/// <param name="Window">The rolling window the activity was counted in.</param>
public sealed record TamagotchiStatus(
    TamagotchiMood Mood,
    double FulfillmentRatio,
    TamagotchiActivity Activity,
    IReadOnlyList<TamagotchiCategoryStatus> Categories,
    TimeSpan Window)
{
    /// <summary>Gets the conversations with known contacts.</summary>
    public int CallsCount => Activity.CallsCount;

    /// <summary>Gets the visits of recognized places.</summary>
    public int PlacesCount => Activity.PlacesCount;

    /// <summary>Gets the documented diary entries.</summary>
    public int DiaryCount => Activity.DiaryCount;

    /// <summary>Gets the minutes of play.</summary>
    public double GameMinutes => Activity.GameMinutes;

    /// <summary>Gets the number of fully fed activities.</summary>
    public int FedCategoryCount => Categories.Count(c => c.IsFed);

    /// <summary>
    /// Gets a value indicating whether two statuses say the same: the record equality compares the categories by reference,
    /// so a status read again would never equal the previous one.
    /// </summary>
    public static bool AreEquivalent(TamagotchiStatus? left, TamagotchiStatus? right)
    {
        if (left is null || right is null)
        {
            return ReferenceEquals(left, right);
        }

        return left.Mood == right.Mood
            && left.FulfillmentRatio.Equals(right.FulfillmentRatio)
            && left.Activity == right.Activity
            && left.Window == right.Window
            && left.Categories.SequenceEqual(right.Categories);
    }

    /// <summary>Gets the status of <paramref name="category"/>.</summary>
    public TamagotchiCategoryStatus For(TamagotchiCategory category) => Categories.Single(c => c.Category == category);
}
