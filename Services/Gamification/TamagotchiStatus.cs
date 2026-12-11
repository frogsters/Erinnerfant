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

    /// <summary>Gets the status of <paramref name="category"/>.</summary>
    public TamagotchiCategoryStatus For(TamagotchiCategory category) => Categories.Single(c => c.Category == category);
}
