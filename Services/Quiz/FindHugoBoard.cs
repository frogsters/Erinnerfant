using System.Globalization;
using System.Text;

namespace Erinnerfant.Services.Quiz;

/// <summary>The steps of one "Finde Hugo" board.</summary>
/// <remarks>Stored as a number in kept games, so existing values must never change.</remarks>
public enum FindHugoPhase
{
    /// <summary>The cards lie face up to be memorized.</summary>
    Memorizing = 0,

    /// <summary>The cards lie face down and the person is searched.</summary>
    Searching = 1,

    /// <summary>Every copy of the person was found.</summary>
    Completed = 2
}

/// <summary>The state of one card while searching.</summary>
/// <remarks>Stored as a number in kept games, so existing values must never change.</remarks>
public enum FindHugoCardState
{
    /// <summary>Face down.</summary>
    Hidden = 0,

    /// <summary>Turned and showing the person searched.</summary>
    Found = 1,

    /// <summary>Turned and showing somebody else; it stays face up, so every miss counts once.</summary>
    Missed = 2
}

/// <summary>What turning a card did.</summary>
public enum FindHugoReveal
{
    /// <summary>Nothing: the card was already turned or the board is not searched.</summary>
    Ignored,

    /// <summary>The card shows the person searched.</summary>
    Hit,

    /// <summary>The card shows somebody else.</summary>
    Miss
}

/// <summary>
/// The cards of one "Finde Hugo" round (issue #28): which person every card shows, the person to find and the cards
/// turned while searching. Created deterministically from a seed, so a kept game is restored exactly.
/// </summary>
public sealed class FindHugoBoard
{
    private const string StateVersion = "1";
    private readonly int[] _people;
    private readonly FindHugoCardState[] _states;

    private FindHugoBoard(int[] people, FindHugoCardState[] states, int targetPerson, int targetCopies, FindHugoPhase phase)
    {
        _people = people;
        _states = states;
        TargetPerson = targetPerson;
        TargetCopies = targetCopies;
        Phase = phase;
    }

    /// <summary>Gets the index of the person to find.</summary>
    public int TargetPerson { get; }

    /// <summary>Gets how many cards show the person to find.</summary>
    public int TargetCopies { get; }

    /// <summary>Gets the current step.</summary>
    public FindHugoPhase Phase { get; private set; }

    /// <summary>Gets the number of cards.</summary>
    public int CardCount => _people.Length;

    /// <summary>Gets the number of copies found.</summary>
    public int Hits => _states.Count(s => s == FindHugoCardState.Found);

    /// <summary>Gets the number of other people turned.</summary>
    public int Misses => _states.Count(s => s == FindHugoCardState.Missed);

    /// <summary>Gets the number of cards turned while searching.</summary>
    public int Moves => Hits + Misses;

    /// <summary>Gets a value indicating whether every copy was found.</summary>
    public bool IsComplete => Phase == FindHugoPhase.Completed;

    /// <summary>
    /// Creates a shuffled board: the target appears exactly <see cref="FindHugoLevel.TargetCopies"/> times and the other
    /// cards cycle through the other people, so nobody else appears much more often than anybody else.
    /// </summary>
    /// <param name="level">The level parameters.</param>
    /// <param name="peopleCount">The number of different people available, at least 2.</param>
    /// <param name="preferredTargets">The first people that should be searched, e.g. real contacts before comic figures; 0 for any.</param>
    /// <param name="seed">The seed of the shuffle.</param>
    public static FindHugoBoard Create(FindHugoLevel level, int peopleCount, int preferredTargets, int seed)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentOutOfRangeException.ThrowIfLessThan(peopleCount, 2);
        var random = new DeterministicRandom(seed);
        var candidates = preferredTargets is > 0 && preferredTargets <= peopleCount ? preferredTargets : peopleCount;
        var target = random.Next(candidates);

        var others = Enumerable.Range(0, peopleCount).Where(p => p != target).ToArray();
        Shuffle(others, random);
        var cards = new int[level.CardCount];
        for (var i = 0; i < cards.Length; i++)
        {
            cards[i] = i < level.TargetCopies ? target : others[(i - level.TargetCopies) % others.Length];
        }

        Shuffle(cards, random);
        return new FindHugoBoard(cards, new FindHugoCardState[cards.Length], target, level.TargetCopies, FindHugoPhase.Memorizing);
    }

    /// <summary>Restores a kept board.</summary>
    /// <param name="level">The level parameters.</param>
    /// <param name="peopleCount">The number of different people of the round.</param>
    /// <param name="state">The text of <see cref="SaveState"/>.</param>
    /// <exception cref="FormatException">The state is damaged or does not fit the level.</exception>
    public static FindHugoBoard Restore(FindHugoLevel level, int peopleCount, string? state)
    {
        ArgumentNullException.ThrowIfNull(level);
        var parts = (state ?? string.Empty).Split(';');
        if (parts.Length != 5 || parts[0] != StateVersion
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var phaseValue)
            || !Enum.IsDefined(typeof(FindHugoPhase), phaseValue)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var target)
            || target >= peopleCount)
        {
            throw new FormatException("The kept board is damaged.");
        }

        var people = parts[3].Split(',').Select(p => int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : -1).ToArray();
        var states = parts[4].Select(c => c - '0').ToArray();
        if (people.Length != level.CardCount || states.Length != level.CardCount
            || people.Any(p => p < 0 || p >= peopleCount)
            || people.Count(p => p == target) != level.TargetCopies
            || states.Any(s => !Enum.IsDefined(typeof(FindHugoCardState), s)))
        {
            throw new FormatException("The kept board does not fit its level.");
        }

        var cardStates = states.Cast<FindHugoCardState>().ToArray();
        for (var i = 0; i < people.Length; i++)
        {
            var isTarget = people[i] == target;
            if ((cardStates[i] == FindHugoCardState.Found && !isTarget) || (cardStates[i] == FindHugoCardState.Missed && isTarget))
            {
                throw new FormatException("The kept board has impossible turned cards.");
            }
        }

        var phase = (FindHugoPhase)phaseValue;
        if (phase == FindHugoPhase.Memorizing && cardStates.Any(s => s != FindHugoCardState.Hidden))
        {
            throw new FormatException("The kept board was turned before searching.");
        }

        var board = new FindHugoBoard(people, cardStates, target, level.TargetCopies, phase);
        if ((board.Hits == board.TargetCopies) != (phase == FindHugoPhase.Completed))
        {
            throw new FormatException("The kept board has a wrong step.");
        }

        return board;
    }

    /// <summary>Gets the person the card shows.</summary>
    public int GetPersonAt(int card) => _people[card];

    /// <summary>Gets the state of the card.</summary>
    public FindHugoCardState GetStateAt(int card) => _states[card];

    /// <summary>Gets a value indicating whether the card shows the person to find.</summary>
    public bool IsTarget(int card) => _people[card] == TargetPerson;

    /// <summary>Turns all cards face down and starts the search; does nothing outside the memorizing step.</summary>
    /// <returns><c>true</c> if the search started.</returns>
    public bool FlipFaceDown()
    {
        if (Phase != FindHugoPhase.Memorizing)
        {
            return false;
        }

        Phase = FindHugoPhase.Searching;
        return true;
    }

    /// <summary>Turns a face-down card while searching.</summary>
    public FindHugoReveal Reveal(int card)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(card);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(card, CardCount);
        if (Phase != FindHugoPhase.Searching || _states[card] != FindHugoCardState.Hidden)
        {
            return FindHugoReveal.Ignored;
        }

        if (!IsTarget(card))
        {
            _states[card] = FindHugoCardState.Missed;
            return FindHugoReveal.Miss;
        }

        _states[card] = FindHugoCardState.Found;
        if (Hits == TargetCopies)
        {
            Phase = FindHugoPhase.Completed;
        }

        return FindHugoReveal.Hit;
    }

    /// <summary>Writes the board as text for a kept game.</summary>
    public string SaveState()
    {
        var builder = new StringBuilder();
        builder.Append(StateVersion).Append(';')
            .Append(((int)Phase).ToString(CultureInfo.InvariantCulture)).Append(';')
            .Append(TargetPerson.ToString(CultureInfo.InvariantCulture)).Append(';')
            .AppendJoin(',', _people.Select(p => p.ToString(CultureInfo.InvariantCulture))).Append(';');
        foreach (var state in _states)
        {
            builder.Append((char)('0' + (int)state));
        }

        return builder.ToString();
    }

    private static void Shuffle(int[] values, DeterministicRandom random)
    {
        for (var i = values.Length - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
