namespace Erinnerfant.Services.Gamification;

/// <summary>Mood of the elephant in the start page header (issue #31).</summary>
public enum TamagotchiMood
{
    /// <summary>Well fed by everyday activity: happy and dancing.</summary>
    Happy,

    /// <summary>A little hungry: sad and tired.</summary>
    Sad,

    /// <summary>Neglected over the whole window: grumpy in a playful, comic way.</summary>
    Angry,

    /// <summary>
    /// Very well fed and with full social contact (issue #91): shown like the happy elephant, with a few extra sparkles.
    /// </summary>
    Overjoyed
}

/// <summary>Helpers that group moods which look alike.</summary>
public static class TamagotchiMoodExtensions
{
    /// <summary>
    /// Gets a value indicating whether the mood is a cheerful one: happy or overjoyed. Both share the happy pose, dance
    /// and meadow; overjoyed only adds sparkles.
    /// </summary>
    public static bool IsCheerful(this TamagotchiMood mood) => mood is TamagotchiMood.Happy or TamagotchiMood.Overjoyed;

    /// <summary>Gets the mood whose pose is drawn: overjoyed uses the happy pose.</summary>
    public static TamagotchiMood PoseOf(this TamagotchiMood mood) => mood == TamagotchiMood.Overjoyed ? TamagotchiMood.Happy : mood;
}
