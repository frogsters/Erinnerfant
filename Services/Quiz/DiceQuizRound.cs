using System.Globalization;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// A "Durchgerüttelt" round (issue #35): the remembered items, the intermediate questions and how far the player got. The
/// items follow from level, mode and seed, so only the progress is kept in the <see cref="GameSession"/>.
/// </summary>
public sealed class DiceQuizRound
{
    private const char Separator = '|';

    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizRound"/> class.
    /// </summary>
    public DiceQuizRound(DiceQuizLevel level, DiceQuizMode mode, int seed, IReadOnlyList<DiceQuizQuestion> questions)
    {
        ArgumentNullException.ThrowIfNull(level);
        Level = level;
        Mode = mode;
        Seed = seed;
        Questions = questions;
        Items = CreateItems(level, mode, seed);
    }

    /// <summary>Gets the level.</summary>
    public DiceQuizLevel Level { get; }

    /// <summary>Gets the stimulus mode.</summary>
    public DiceQuizMode Mode { get; }

    /// <summary>Gets the seed the items were drawn with.</summary>
    public int Seed { get; }

    /// <summary>Gets the remembered items.</summary>
    public IReadOnlyList<DiceQuizItem> Items { get; }

    /// <summary>Gets the intermediate questions.</summary>
    public IReadOnlyList<DiceQuizQuestion> Questions { get; }

    /// <summary>Gets or sets the current step.</summary>
    public DiceQuizPhase Phase { get; set; }

    /// <summary>Gets or sets the index of the current intermediate question.</summary>
    public int QuestionIndex { get; set; }

    /// <summary>Gets or sets the profile answers of the round compared with an earlier answer.</summary>
    public int ProfileCompared { get; set; }

    /// <summary>Gets or sets the compared profile answers that agreed.</summary>
    public int ProfileConsistent { get; set; }

    /// <summary>Gets the current intermediate question, or <c>null</c> outside the questions.</summary>
    public DiceQuizQuestion? CurrentQuestion =>
        Phase == DiceQuizPhase.Distracting && QuestionIndex < Questions.Count ? Questions[QuestionIndex] : null;

    /// <summary>Draws the items of a round: repeats allowed for dice and digits, a number combination has one digit more.</summary>
    public static IReadOnlyList<DiceQuizItem> CreateItems(DiceQuizLevel level, DiceQuizMode mode, int seed)
    {
        ArgumentNullException.ThrowIfNull(level);
        var pool = DiceQuizItemPool.For(mode);
        var count = mode == DiceQuizMode.Numbers ? level.ItemCount + 1 : level.ItemCount;
        var random = new DeterministicRandom(seed);
        if (DiceQuizItemPool.AllowsRepeats(mode))
        {
            // A number combination never starts with 0.
            return Enumerable.Range(0, count)
                .Select(i => mode == DiceQuizMode.Numbers && i == 0 ? pool[1 + random.Next(pool.Count - 1)] : pool[random.Next(pool.Count)])
                .ToList();
        }

        var remaining = pool.ToList();
        var items = new List<DiceQuizItem>();
        for (var i = 0; i < Math.Min(count, pool.Count); i++)
        {
            var index = random.Next(remaining.Count);
            items.Add(remaining[index]);
            remaining.RemoveAt(index);
        }

        return items;
    }

    /// <summary>Gets the round as a kept game.</summary>
    public GameSession ToSession(Guid id, PlayerKind player, TimeSpan elapsed, DateTime startedAtUtc, DateTime savedAtUtc) => new()
    {
        Id = id,
        QuizType = QuizType.DiceQuiz,
        Player = player,
        DifficultyLevel = Level.Level,
        Seed = Seed,
        BoardState = string.Join(
            Separator,
            ((int)Mode).ToString(CultureInfo.InvariantCulture),
            ((int)Phase).ToString(CultureInfo.InvariantCulture),
            QuestionIndex.ToString(CultureInfo.InvariantCulture),
            ProfileCompared.ToString(CultureInfo.InvariantCulture),
            ProfileConsistent.ToString(CultureInfo.InvariantCulture),
            string.Join(',', Questions.Select(q => q.Id))),
        Moves = QuestionIndex,
        ElapsedSeconds = Math.Max(0, elapsed.TotalSeconds),
        StartedAtUtc = startedAtUtc,
        UpdatedAtUtc = savedAtUtc
    };

    /// <summary>Restores a kept round.</summary>
    /// <exception cref="FormatException">The kept game is damaged.</exception>
    public static DiceQuizRound Restore(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.QuizType != QuizType.DiceQuiz || session.DifficultyLevel < 1 || session.DifficultyLevel > DiceQuizLevelCatalog.MaxLevel)
        {
            throw new FormatException("The kept game is no \"Durchgerüttelt\" of a known level.");
        }

        var fields = session.BoardState.Split(Separator);
        if (fields.Length != 6
            || !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var mode) || !Enum.IsDefined(typeof(DiceQuizMode), mode)
            || !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var phase) || !Enum.IsDefined(typeof(DiceQuizPhase), phase)
            || !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out var index)
            || !int.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out var compared)
            || !int.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out var consistent))
        {
            throw new FormatException("The kept \"Durchgerüttelt\" is damaged.");
        }

        var questions = fields[5].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(DiceQuizQuestion.FromId).ToList();
        if (index > questions.Count)
        {
            throw new FormatException("The kept question index is out of range.");
        }

        return new DiceQuizRound(DiceQuizLevelCatalog.Get(session.DifficultyLevel), (DiceQuizMode)mode, session.Seed, questions)
        {
            Phase = (DiceQuizPhase)phase,
            QuestionIndex = index,
            ProfileCompared = compared,
            ProfileConsistent = consistent
        };
    }
}
