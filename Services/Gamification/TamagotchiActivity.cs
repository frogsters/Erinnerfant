namespace Erinnerfant.Services.Gamification;

/// <summary>The everyday activity counted within the window of the elephant (issue #31).</summary>
/// <param name="CallsCount">Conversations with known contacts that lasted long enough.</param>
/// <param name="PlacesCount">Visits of recognized places and plausible trips.</param>
/// <param name="DiaryCount">Diary entries the senior documented.</param>
/// <param name="GameMinutes">Minutes spent playing; scores and accuracy are never part of it.</param>
public sealed record TamagotchiActivity(int CallsCount, int PlacesCount, int DiaryCount, double GameMinutes)
{
    /// <summary>Gets an activity without anything counted.</summary>
    public static TamagotchiActivity None { get; } = new(0, 0, 0, 0);

    /// <summary>Gets the counted amount of <paramref name="category"/>.</summary>
    public double AmountOf(TamagotchiCategory category) => category switch
    {
        TamagotchiCategory.Calls => CallsCount,
        TamagotchiCategory.Places => PlacesCount,
        TamagotchiCategory.Diary => DiaryCount,
        _ => GameMinutes
    };
}
