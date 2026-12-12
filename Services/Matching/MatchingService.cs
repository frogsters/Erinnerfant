using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Matching;

/// <summary>
/// Default <see cref="IMatchingService"/>: deterministic German matching rules, with the optional AI fallback asked
/// only for unknown inputs. Unknown inputs are never stored.
/// </summary>
public sealed class MatchingService : IMatchingService
{
    private const int NegationWindow = 2;

    // Phrases are matched longest first; each one is a clear yes or no signal.
    private static readonly (string[] Words, AnswerPolarity Polarity)[] SignalPhrases = Build(
        ("auf gar keinen fall", AnswerPolarity.No), ("auf keinen fall", AnswerPolarity.No), ("ganz und gar nicht", AnswerPolarity.No),
        ("auf jeden fall", AnswerPolarity.Yes), ("ich glaube schon", AnswerPolarity.Yes), ("eigentlich schon", AnswerPolarity.Yes),
        ("glaube schon", AnswerPolarity.Yes), ("oder doch", AnswerPolarity.Yes), ("na klar", AnswerPolarity.Yes),
        ("kein problem", AnswerPolarity.Yes), ("warum nicht", AnswerPolarity.Yes), ("nicht schlecht", AnswerPolarity.Yes),
        ("glaube nicht", AnswerPolarity.No), ("glaub nicht", AnswerPolarity.No), ("eher nicht", AnswerPolarity.No),
        ("stimmt nicht", AnswerPolarity.No), ("gar nicht", AnswerPolarity.No), ("doch nicht", AnswerPolarity.No),
        ("lieber nicht", AnswerPolarity.No), ("nicht wirklich", AnswerPolarity.No), ("eigentlich nicht", AnswerPolarity.No),
        ("ja", AnswerPolarity.Yes), ("jawohl", AnswerPolarity.Yes), ("jaja", AnswerPolarity.Yes), ("jo", AnswerPolarity.Yes),
        ("jep", AnswerPolarity.Yes), ("doch", AnswerPolarity.Yes), ("genau", AnswerPolarity.Yes), ("richtig", AnswerPolarity.Yes),
        ("stimmt", AnswerPolarity.Yes), ("schon", AnswerPolarity.Yes), ("sicher", AnswerPolarity.Yes), ("klar", AnswerPolarity.Yes),
        ("natuerlich", AnswerPolarity.Yes), ("freilich", AnswerPolarity.Yes), ("gerne", AnswerPolarity.Yes), ("gern", AnswerPolarity.Yes),
        ("korrekt", AnswerPolarity.Yes), ("absolut", AnswerPolarity.Yes), ("okay", AnswerPolarity.Yes), ("ok", AnswerPolarity.Yes),
        ("nein", AnswerPolarity.No), ("nee", AnswerPolarity.No), ("noe", AnswerPolarity.No), ("nicht", AnswerPolarity.No),
        ("kein", AnswerPolarity.No), ("keine", AnswerPolarity.No), ("keinen", AnswerPolarity.No), ("keiner", AnswerPolarity.No),
        ("keinem", AnswerPolarity.No), ("keines", AnswerPolarity.No), ("nie", AnswerPolarity.No), ("niemals", AnswerPolarity.No),
        ("nimmer", AnswerPolarity.No), ("nichts", AnswerPolarity.No), ("falsch", AnswerPolarity.No));

    private static readonly HashSet<string> Negators = new(StringComparer.Ordinal)
    {
        "nicht", "kein", "keine", "keinen", "keiner", "keinem", "keines", "nie", "niemals", "nimmer"
    };

    private static readonly HashSet<string> Revokers = new(StringComparer.Ordinal) { "nein", "nee", "noe", "falsch", "quatsch" };

    private readonly IUnknownMatchAiFallback _aiFallback;
    private readonly ILogger<MatchingService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MatchingService"/> class.
    /// </summary>
    public MatchingService(IUnknownMatchAiFallback aiFallback, ILogger<MatchingService> logger)
    {
        _aiFallback = aiFallback;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Normalize(string? input) => TextNormalizer.Normalize(input);

    /// <inheritdoc />
    public AnswerPolarity DetectPolarity(string? input) => DetectPolarity(TextNormalizer.Tokenize(input));

    /// <inheritdoc />
    public IReadOnlyList<int> ExtractNumbers(string? input) => ExtractNumbers(TextNormalizer.Tokenize(input));

    /// <inheritdoc />
    public MatchResult Evaluate(string? input, AnswerKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var normalized = Normalize(input);
        var tokens = TextNormalizer.Tokenize(input);
        if (tokens.Length == 0)
        {
            return new MatchResult(MatchOutcome.Unknown, normalized);
        }

        if (key.ExpectedPolarity is { } expected)
        {
            var polarity = DetectPolarity(tokens);
            var outcome = polarity == AnswerPolarity.None ? MatchOutcome.Unknown
                : polarity == expected ? MatchOutcome.Matched
                : MatchOutcome.Rejected;
            return new MatchResult(outcome, normalized, Polarity: polarity);
        }

        var inputKey = string.Join(' ', tokens);
        var exact = key.Accepted.FirstOrDefault(a => TextNormalizer.ToMatchKey(a) == inputKey);
        if (exact is not null)
        {
            return new MatchResult(MatchOutcome.Matched, normalized, exact);
        }

        if (key.Accepted.Count > 0 && key.Accepted.All(IsNumeric))
        {
            var numbers = ExtractNumbers(tokens);
            if (numbers.Count == 0)
            {
                return new MatchResult(MatchOutcome.Unknown, normalized);
            }

            var hit = key.Accepted.FirstOrDefault(a => NumbersEqual(ExtractNumbers(TextNormalizer.Tokenize(a)), numbers, key.IgnoreOrder));
            return hit is null
                ? new MatchResult(MatchOutcome.Rejected, normalized)
                : new MatchResult(MatchOutcome.Matched, normalized, hit);
        }

        var mentions = FindMentions(tokens, key.Accepted, isAccepted: true)
            .Concat(FindMentions(tokens, key.Rejected ?? [], isAccepted: false));
        // The last clear signal decides; a negated wrong answer is no signal.
        var last = RemoveOverlaps(mentions).LastOrDefault(m => m.IsAccepted || !m.IsNegated);
        if (last is null)
        {
            return new MatchResult(MatchOutcome.Unknown, normalized);
        }

        return new MatchResult(last.IsAccepted && !last.IsNegated ? MatchOutcome.Matched : MatchOutcome.Rejected, normalized, last.Answer);
    }

    /// <inheritdoc />
    public async Task<MatchResult> MatchAsync(string? input, AnswerKey key, CancellationToken cancellationToken = default)
    {
        var result = Evaluate(input, key);
        if (result.Outcome != MatchOutcome.Unknown)
        {
            return result;
        }

        IReadOnlyList<string> candidates = key.ExpectedPolarity is null ? [.. key.Accepted, .. key.Rejected ?? []] : ["ja", "nein"];
        var rephrased = await RephraseAsync(input, result.NormalizedInput, key.Question, candidates, cancellationToken).ConfigureAwait(false);
        if (rephrased is null)
        {
            return result;
        }

        var retried = Evaluate(rephrased, key);
        return retried.Outcome == MatchOutcome.Unknown ? result : retried with { ResolvedByAi = true };
    }

    /// <inheritdoc />
    public ListMatchResult EvaluateItems(string? input, IReadOnlyList<AnswerKey> expected, IReadOnlyList<AnswerKey> others, ItemOrder order)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(others);
        var tokens = TextNormalizer.Tokenize(input);
        if (tokens.Length == 0 || expected.Count == 0)
        {
            return new ListMatchResult(MatchOutcome.Unknown, 0, expected.Count);
        }

        int hits;
        if (expected.All(k => k.Accepted.Count > 0 && k.Accepted.All(IsNumeric)))
        {
            var named = ExtractNumbers(tokens);
            if (named.Count == 0)
            {
                return new ListMatchResult(MatchOutcome.Unknown, 0, expected.Count);
            }

            var wanted = expected.Select(k => ExtractNumbers(TextNormalizer.Tokenize(k.Accepted[0]))).SelectMany(n => n).ToList();
            hits = order == ItemOrder.Ordered ? CountOrderedDigits(wanted, named) : CountCommon(wanted, named);
        }
        else
        {
            var items = expected.Select((k, i) => (Key: k, Expected: true, Index: i))
                .Concat(others.Select((k, i) => (Key: k, Expected: false, Index: i)))
                .ToList();
            var mentions = items
                .SelectMany(item => FindMentions(tokens, item.Key.Accepted, item.Expected).Select(m => (m, item)))
                .ToList();
            if (mentions.Count == 0)
            {
                return new ListMatchResult(MatchOutcome.Unknown, 0, expected.Count);
            }

            var kept = RemoveOverlaps(mentions.Select(x => x.m)).ToHashSet();
            hits = mentions
                .Where(x => x.item.Expected && kept.Contains(x.m))
                .GroupBy(x => x.item.Index)
                .Count(g => !g.MaxBy(x => x.m.Start).m.IsNegated);
        }

        hits = Math.Min(hits, expected.Count);
        return new ListMatchResult(hits == expected.Count ? MatchOutcome.Matched : MatchOutcome.Rejected, hits, expected.Count);
    }

    /// <inheritdoc />
    public async Task<ListMatchResult> MatchItemsAsync(string? input, IReadOnlyList<AnswerKey> expected, IReadOnlyList<AnswerKey> others, ItemOrder order, CancellationToken cancellationToken = default)
    {
        var result = EvaluateItems(input, expected, others, order);
        if (result.Outcome != MatchOutcome.Unknown)
        {
            return result;
        }

        var candidates = expected.Concat(others).SelectMany(k => k.Accepted).ToList();
        var rephrased = await RephraseAsync(input, Normalize(input), expected.FirstOrDefault()?.Question, candidates, cancellationToken).ConfigureAwait(false);
        if (rephrased is null)
        {
            return result;
        }

        var retried = EvaluateItems(rephrased, expected, others, order);
        return retried.Outcome == MatchOutcome.Unknown ? result : retried with { ResolvedByAi = true };
    }

    internal static AnswerPolarity DetectPolarity(string[] tokens)
    {
        var last = AnswerPolarity.None;
        for (var i = 0; i < tokens.Length;)
        {
            var phrase = SignalPhrases.FirstOrDefault(p => StartsWith(tokens, i, p.Words));
            if (phrase.Words is null)
            {
                i++;
                continue;
            }

            var polarity = phrase.Polarity;
            var next = i + phrase.Words.Length;
            // A plain negation directly before a signal word flips it: "nicht richtig" is no, "nicht falsch" is yes.
            if (phrase.Words.Length == 1 && Negators.Contains(phrase.Words[0]) && next < tokens.Length)
            {
                var following = SignalPhrases.FirstOrDefault(p => p.Words.Length == 1 && p.Words[0] == tokens[next] && !Negators.Contains(p.Words[0]));
                if (following.Words is not null)
                {
                    polarity = following.Polarity == AnswerPolarity.Yes ? AnswerPolarity.No : AnswerPolarity.Yes;
                    next++;
                }
            }

            last = polarity;
            i = next;
        }

        return last;
    }

    internal static List<int> ExtractNumbers(string[] tokens)
    {
        var numbers = new List<int>();
        for (var i = 0; i < tokens.Length; i++)
        {
            if (!GermanNumbers.TryParse(tokens[i], out var value))
            {
                continue;
            }

            // "eine drei": the article before another number is no number of its own.
            if (GermanNumbers.IsArticle(tokens[i]) && i + 1 < tokens.Length && GermanNumbers.TryParse(tokens[i + 1], out _))
            {
                continue;
            }

            if (IsNegated(tokens, i, i + 1))
            {
                continue;
            }

            numbers.Add(value);
        }

        return numbers;
    }

    private async Task<string?> RephraseAsync(string? input, string normalized, string? question, IReadOnlyList<string> candidates, CancellationToken cancellationToken)
    {
        try
        {
            var rephrased = await _aiFallback
                .TryRephraseAsync(new UnknownMatchContext(input ?? string.Empty, normalized, question, candidates), cancellationToken)
                .ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(rephrased) ? null : rephrased;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The AI layer is optional: a failure leaves the input unknown, so it is discarded as before.
            _logger.LogWarning(ex, "The AI fallback of the answer matching failed");
            return null;
        }
    }

    private static bool IsNumeric(string answer)
    {
        var tokens = TextNormalizer.Tokenize(answer).Where(t => t != "und").ToArray();
        return tokens.Length > 0 && tokens.All(t => GermanNumbers.TryParse(t, out _));
    }

    private static bool NumbersEqual(IReadOnlyList<int> expected, IReadOnlyList<int> actual, bool ignoreOrder)
    {
        if (ignoreOrder)
        {
            return expected.Count == actual.Count && CountCommon(expected, actual) == expected.Count;
        }

        return expected.SequenceEqual(actual) || Digits(expected) == Digits(actual);
    }

    private static string Digits(IEnumerable<int> numbers) => string.Concat(numbers.Select(n => n.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    private static int CountCommon(IReadOnlyList<int> expected, IReadOnlyList<int> actual)
    {
        var left = actual.GroupBy(n => n).ToDictionary(g => g.Key, g => g.Count());
        var common = 0;
        foreach (var n in expected)
        {
            if (left.TryGetValue(n, out var count) && count > 0)
            {
                left[n] = count - 1;
                common++;
            }
        }

        return common;
    }

    private static int CountOrderedDigits(IReadOnlyList<int> expected, IReadOnlyList<int> actual)
    {
        var wanted = Digits(expected);
        var named = Digits(actual);
        var hits = 0;
        for (var i = 0; i < Math.Min(wanted.Length, named.Length); i++)
        {
            if (wanted[i] == named[i])
            {
                hits++;
            }
        }

        return named.Length > wanted.Length ? Math.Max(0, hits - (named.Length - wanted.Length)) : hits;
    }

    private static List<Mention> FindMentions(string[] tokens, IReadOnlyList<string> answers, bool isAccepted)
    {
        var mentions = new List<Mention>();
        foreach (var answer in answers)
        {
            var words = TextNormalizer.Tokenize(answer);
            if (words.Length == 0)
            {
                continue;
            }

            for (var i = 0; i + words.Length <= tokens.Length; i++)
            {
                if (Enumerable.Range(0, words.Length).All(w => TokensMatch(tokens[i + w], words[w])))
                {
                    mentions.Add(new Mention(answer, i, i + words.Length, isAccepted, IsNegated(tokens, i, i + words.Length)));
                }
            }
        }

        return mentions;
    }

    private static IEnumerable<Mention> RemoveOverlaps(IEnumerable<Mention> mentions)
    {
        var kept = new List<Mention>();
        foreach (var mention in mentions.OrderByDescending(m => m.End - m.Start).ThenBy(m => m.Start))
        {
            if (!kept.Any(k => mention.Start < k.End && k.Start < mention.End))
            {
                kept.Add(mention);
            }
        }

        return kept.OrderBy(m => m.Start);
    }

    private static bool IsNegated(string[] tokens, int start, int end)
    {
        for (var i = Math.Max(0, start - NegationWindow); i < start; i++)
        {
            if (Negators.Contains(tokens[i]))
            {
                return true;
            }
        }

        // "drei, nein, fünf" or "Elefant, ich meine Biene": a correction right after revokes the answer.
        return end < tokens.Length
            && (Revokers.Contains(tokens[end]) || (tokens[end] == "ich" && end + 1 < tokens.Length && tokens[end + 1] == "meine"));
    }

    private static bool TokensMatch(string token, string word)
    {
        if (token == word)
        {
            return true;
        }

        if (GermanNumbers.TryParse(token, out var a) && GermanNumbers.TryParse(word, out var b))
        {
            return a == b;
        }

        // Small slips of typing or speech recognition, e.g. "Elefannt", only for longer words.
        return word.Length >= 5 && Math.Abs(token.Length - word.Length) <= 1 && Distance(token, word) <= 1;
    }

    private static int Distance(string a, string b)
    {
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var current = new int[b.Length + 1];
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            }

            previous = current;
        }

        return previous[b.Length];
    }

    private static bool StartsWith(string[] tokens, int index, string[] words) =>
        index + words.Length <= tokens.Length && Enumerable.Range(0, words.Length).All(w => tokens[index + w] == words[w]);

    private static (string[] Words, AnswerPolarity Polarity)[] Build(params (string Phrase, AnswerPolarity Polarity)[] phrases) =>
        phrases.Select(p => (p.Phrase.Split(' '), p.Polarity)).OrderByDescending(p => p.Item1.Length).ToArray();

    private sealed record Mention(string Answer, int Start, int End, bool IsAccepted, bool IsNegated);
}
