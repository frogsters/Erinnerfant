namespace Erinnerfant.Services.Gamification;

/// <summary>The everyday activities that feed the elephant (issue #31); cognitive results never count.</summary>
public enum TamagotchiCategory
{
    /// <summary>Conversations with known contacts.</summary>
    Calls,

    /// <summary>Recognized places and trips.</summary>
    Places,

    /// <summary>Documented diary entries.</summary>
    Diary,

    /// <summary>Time spent playing the recommended games, regardless of the result.</summary>
    Games
}
