using System.Globalization;
using System.Text;
using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// One concrete "Finde Hugo" round created by the <see cref="IFindHugoEngine"/>: the fixed level parameters, the seed
/// the cards were shuffled with, the people of the photo pool and the board.
/// </summary>
/// <param name="Level">The level parameters.</param>
/// <param name="Seed">The seed of the shuffle.</param>
/// <param name="People">The people on the cards, real contacts before comic figures.</param>
/// <param name="Board">The cards with their current state.</param>
public sealed record FindHugoRound(FindHugoLevel Level, int Seed, IReadOnlyList<PoolPhoto> People, FindHugoBoard Board)
{
    private const char PeopleSeparator = ',';
    private const char FieldSeparator = '|';
    private const char SectionSeparator = '\n';

    /// <summary>Gets the quiz type of every "Finde Hugo" round.</summary>
    public static QuizType QuizType => QuizType.FindHugo;

    /// <summary>Gets the person to find.</summary>
    public PoolPhoto Target => People[Board.TargetPerson];

    /// <summary>Gets the name of the person to find.</summary>
    public string TargetName => Target.DisplayName ?? string.Empty;

    /// <summary>Creates the stored game of this round, so it can be continued later.</summary>
    /// <param name="id">The id of the kept game.</param>
    /// <param name="player">Who plays.</param>
    /// <param name="elapsed">The search time so far.</param>
    /// <param name="startedAtUtc">When the round was started, in UTC.</param>
    /// <param name="savedAtUtc">The moment of saving, in UTC.</param>
    public GameSession ToSession(Guid id, PlayerKind player, TimeSpan elapsed, DateTime startedAtUtc, DateTime savedAtUtc) => new()
    {
        Id = id,
        QuizType = QuizType,
        Player = player,
        DifficultyLevel = Level.Level,
        Seed = Seed,
        BoardState = WritePeople(People) + SectionSeparator + Board.SaveState(),
        Moves = Board.Moves,
        ElapsedSeconds = Math.Max(0, elapsed.TotalSeconds),
        StartedAtUtc = startedAtUtc,
        UpdatedAtUtc = savedAtUtc
    };

    /// <summary>Splits the kept state of <see cref="ToSession"/> into the people and the board text.</summary>
    /// <exception cref="FormatException">The state is damaged.</exception>
    internal static (IReadOnlyList<PoolPhoto> People, string Board) ReadState(string? state)
    {
        var sections = (state ?? string.Empty).Split(SectionSeparator);
        if (sections.Length != 2 || sections[0].Length == 0)
        {
            throw new FormatException("The kept game is damaged.");
        }

        try
        {
            var people = sections[0].Split(PeopleSeparator).Select(ReadPerson).ToList();
            return (people, sections[1]);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or IndexOutOfRangeException)
        {
            throw new FormatException("The kept people are damaged.", ex);
        }
    }

    private static string WritePeople(IReadOnlyList<PoolPhoto> people) => string.Join(
        PeopleSeparator,
        people.Select(p => string.Join(
            FieldSeparator,
            ((int)p.Kind).ToString(CultureInfo.InvariantCulture),
            Encode(p.Source),
            Encode(p.DisplayName ?? string.Empty))));

    private static PoolPhoto ReadPerson(string text)
    {
        var fields = text.Split(FieldSeparator);
        if (fields.Length != 3 || !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var kind)
            || !Enum.IsDefined(typeof(PoolPhotoKind), kind))
        {
            throw new FormatException("A kept person is damaged.");
        }

        var source = Decode(fields[1]);
        var name = Decode(fields[2]);
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(name))
        {
            throw new FormatException("A kept person has no photo or name.");
        }

        return new PoolPhoto(source, (PoolPhotoKind)kind, name);
    }

    private static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

    private static string Decode(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value));
}
