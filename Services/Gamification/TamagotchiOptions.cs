namespace Erinnerfant.Services.Gamification;

/// <summary>Window and targets of the elephant's feeding (issue #31).</summary>
public sealed record TamagotchiOptions
{
    /// <summary>Gets the rolling window; 48 hours, so a single quiet day does not punish right away.</summary>
    public TimeSpan Window { get; init; } = TimeSpan.FromHours(48);

    /// <summary>Gets the conversations with known contacts that fully feed the elephant within the window.</summary>
    public int CallsTarget { get; init; } = 2;

    /// <summary>Gets the place visits that fully feed the elephant within the window.</summary>
    public int PlacesTarget { get; init; } = 2;

    /// <summary>Gets the diary entries that fully feed the elephant within the window.</summary>
    public int DiaryTarget { get; init; } = 2;

    /// <summary>Gets the minutes of play that fully feed the elephant within the window.</summary>
    public double GameMinutesTarget { get; init; } = 20;

    /// <summary>Gets the share of fulfillment from which the elephant is happy.</summary>
    public double HappyThreshold { get; init; } = 0.65;

    /// <summary>Gets the number of fully fed categories that make the elephant happy on their own.</summary>
    public int HappyFedCategories { get; init; } = 2;

    /// <summary>Gets the share of fulfillment from which the elephant can be overjoyed (issue #91).</summary>
    public double OverjoyedThreshold { get; init; } = 0.8;

    /// <summary>Gets the number of fully fed categories from which the elephant can be overjoyed (issue #91).</summary>
    public int OverjoyedFedCategories { get; init; } = 3;

    /// <summary>
    /// Gets the fill of the calls activity the elephant needs to be happy (issue #91): it never becomes happy alone,
    /// without conversations with known contacts. A disabled calls activity skips this gate.
    /// </summary>
    public double HappyCallsFill { get; init; } = 0.5;

    /// <summary>
    /// Gets the number of old open tasks from which the elephant is at most sad (issue #111): visible tasks that are
    /// still open and older than <see cref="Window"/>. Fewer old open tasks do not change the mood.
    /// </summary>
    public int OldOpenTasksForMoodCap { get; init; } = 3;

    /// <summary>Gets the share of fulfillment below which the elephant becomes grumpy.</summary>
    public double SadThreshold { get; init; } = 0.25;

    /// <summary>
    /// Gets the options of the demo mode (issue #33): a window of minutes and single activities as targets, so every mood
    /// change can be shown live.
    /// </summary>
    public static TamagotchiOptions DemoMode { get; } = new()
    {
        Window = global::Erinnerfant.Services.Demo.DemoModeTimings.TamagotchiWindow,
        CallsTarget = 1,
        PlacesTarget = 1,
        DiaryTarget = 1,
        GameMinutesTarget = 1
    };

    /// <summary>Gets the target of <paramref name="category"/>.</summary>
    public double TargetOf(TamagotchiCategory category) => category switch
    {
        TamagotchiCategory.Calls => CallsTarget,
        TamagotchiCategory.Places => PlacesTarget,
        TamagotchiCategory.Diary => DiaryTarget,
        _ => GameMinutesTarget
    };
}
