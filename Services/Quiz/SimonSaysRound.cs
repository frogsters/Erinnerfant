using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// One "Klangfolge" round (issue #46): the fixed level and its tone sequences, which are the same in every round of the
/// level.
/// </summary>
/// <param name="Level">The level parameters.</param>
/// <param name="Sequences">The sequences in their order, each with <see cref="SimonSaysLevel.SequenceLength"/> tones.</param>
public sealed record SimonSaysRound(SimonSaysLevel Level, IReadOnlyList<IReadOnlyList<SimonPad>> Sequences)
{
    /// <summary>The four pads in their fixed order on screen: top left, top right, bottom left, bottom right.</summary>
    public static readonly IReadOnlyList<SimonPad> Pads = [SimonPad.Red, SimonPad.Blue, SimonPad.Yellow, SimonPad.Green];

    /// <summary>Gets the quiz type of every "Klangfolge" round.</summary>
    public static QuizType QuizType => QuizType.SimonSays;

    /// <summary>
    /// Creates the sequences of a level from its fixed seed: a pad never plays twice in a row, so every tone is clearly
    /// a new one, and the sequences of a round differ from each other.
    /// </summary>
    /// <param name="level">The level.</param>
    public static SimonSaysRound Create(SimonSaysLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var random = new Random(SimonSaysLevelCatalog.SeedFor(level.Level));
        var sequences = new List<IReadOnlyList<SimonPad>>(SimonSaysLevel.SequencesPerRound);
        while (sequences.Count < SimonSaysLevel.SequencesPerRound)
        {
            var sequence = new List<SimonPad>(level.SequenceLength);
            SimonPad? previous = null;
            for (var i = 0; i < level.SequenceLength; i++)
            {
                var options = Pads.Where(p => p != previous).ToArray();
                var pad = options[random.Next(options.Length)];
                sequence.Add(pad);
                previous = pad;
            }

            if (!sequences.Any(s => s.SequenceEqual(sequence)))
            {
                sequences.Add(sequence);
            }
        }

        return new SimonSaysRound(level, sequences);
    }
}
