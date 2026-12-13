using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Services.Demo;

/// <summary>
/// Temporary demo mood of the elephant (issue #73): while set, the start page shows it instead of the mood calculated
/// from the real activity. It lives in memory only, so it never touches activity, feeding or statistics data and is
/// gone after a restart of the app.
/// </summary>
public interface IDemoMoodOverride
{
    /// <summary>Gets the demo mood, or <c>null</c> in real operation.</summary>
    TamagotchiMood? Mood { get; }

    /// <summary>Gets a value indicating whether a demo mood is set.</summary>
    bool IsActive { get; }

    /// <summary>Raised after the demo mood was set or reset; may be raised on any thread.</summary>
    event EventHandler? Changed;

    /// <summary>Sets the demo mood; <c>null</c> returns to real operation.</summary>
    /// <param name="mood">The mood to show.</param>
    void Set(TamagotchiMood? mood);

    /// <summary>Returns to real operation.</summary>
    void Reset();

    /// <summary>Gets <paramref name="status"/> with the demo mood, or unchanged in real operation.</summary>
    /// <param name="status">The real status.</param>
    TamagotchiStatus Apply(TamagotchiStatus status);
}
