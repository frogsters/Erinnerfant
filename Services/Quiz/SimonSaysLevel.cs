namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed parameters of one "Klangfolge" level (issue #46). The game scales only by the length of the tone sequence,
/// so the tempo is the same in every level and scores stay comparable over weeks (issue #26).
/// </summary>
/// <param name="Level">The level number, from 1 to <see cref="SimonSaysLevelCatalog.MaxLevel"/>.</param>
/// <param name="SequenceLength">The tones of every sequence of the level: as many as the level number.</param>
public sealed record SimonSaysLevel(int Level, int SequenceLength)
{
    /// <summary>The sequences played and repeated in one round of every level.</summary>
    public const int SequencesPerRound = 3;

    /// <summary>The tries a sequence gets: after a first mistake it is played once more.</summary>
    public const int AttemptsPerSequence = 2;

    /// <summary>How long a pad lights up while its tone plays.</summary>
    public static readonly TimeSpan ToneDuration = TimeSpan.FromMilliseconds(700);

    /// <summary>The calm pause between two tones of a sequence.</summary>
    public static readonly TimeSpan ToneGap = TimeSpan.FromMilliseconds(350);

    /// <summary>The pause before a sequence is played, so the player can get ready to listen.</summary>
    public static readonly TimeSpan LeadIn = TimeSpan.FromMilliseconds(900);

    /// <summary>How long the feedback after a sequence stays before the next one starts.</summary>
    public static readonly TimeSpan FeedbackPause = TimeSpan.FromMilliseconds(1500);

    /// <summary>How long a tapped pad lights up.</summary>
    public static readonly TimeSpan TapFlash = TimeSpan.FromMilliseconds(300);

    /// <summary>How long the player's turn waits for the next tap before it counts as a slip.</summary>
    public static readonly TimeSpan ResponseWindow = TimeSpan.FromSeconds(10);

    /// <summary>The time per tap of a confident player; faster taps get the full speed share.</summary>
    public static readonly TimeSpan ReferenceTapTime = TimeSpan.FromMilliseconds(1100);
}
