namespace Erinnerfant.Models.Quiz;

/// <summary>
/// Who plays a game, chosen on the "Wer spielt?" screen before every game (issue #26); stored as a number, so existing
/// values must never change.
/// </summary>
public enum PlayerKind
{
    /// <summary>The app's primary user; only these games write scores, aborts and personal bests.</summary>
    MainUser = 0,

    /// <summary>A guest, e.g. a grandchild; guest games are never scored.</summary>
    Guest = 1
}
