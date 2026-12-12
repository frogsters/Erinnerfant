using Erinnerfant.Services.Matching;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers every rule of the central answer matching (issue #35).</summary>
public class MatchingServiceTests
{
    private readonly RecordingAiFallback _ai = new();
    private readonly MatchingService _matching;

    public MatchingServiceTests()
    {
        _matching = new MatchingService(_ai, NullLogger<MatchingService>.Instance);
    }

    [Theory]
    [InlineData("  Hallo, WELT!  ", "hallo welt")]
    [InlineData("Ca. 5 Min.", "circa 5 minuten")]
    [InlineData("z.B. Brot", "zum beispiel brot")]
    [InlineData("z. B. Brot", "zum beispiel brot")]
    [InlineData("Brot bzw. Semmel", "brot beziehungsweise semmel")]
    [InlineData("Nr. 7", "nummer 7")]
    [InlineData("Hauptstr. 3", "hauptstrasse 3")]
    [InlineData("Str. der Einheit", "strasse der einheit")]
    [InlineData("u.a. Äpfel", "unter anderem äpfel")]
    [InlineData("evtl. morgen", "eventuell morgen")]
    [InlineData("vllt. später", "vielleicht später")]
    [InlineData("2 Std.", "2 stunden")]
    [InlineData("Grüß Gott – geht's?", "grüß gott gehts")]
    [InlineData(null, "")]
    public void Normalize_LowerCasesExpandsAbbreviationsAndRemovesPunctuation(string? input, string expected) =>
        Assert.Equal(expected, _matching.Normalize(input));

    [Theory]
    [InlineData("München", "Muenchen")]
    [InlineData("STRASSE", "Straße")]
    [InlineData("Café", "cafe")]
    [InlineData("Größe", "groesse")]
    public void Matching_ToleratesUmlautsSharpSAndDiacritics(string input, string accepted) =>
        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate(input, AnswerKey.Of(accepted)).Outcome);

    [Theory]
    [InlineData("Kaffee")]
    [InlineData("Ich trinke am liebsten Kaffee.")]
    [InlineData("einen kaffee bitte")]
    [InlineData("Kafee")]
    public void AcceptedAnswers_MatchExactlyAsPhraseOrWithASmallSlip(string input) =>
        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate(input, new AnswerKey(["Kaffee"], ["Tee"])).Outcome);

    [Fact]
    public void Synonyms_AreAcceptedAndKnownWrongAnswersRejected()
    {
        var key = new AnswerKey(["Semmel", "Brötchen", "Weckerl"], ["Brot"]);

        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate("ein Brötchen", key).Outcome);
        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate("Weckerl", key).Outcome);
        Assert.Equal(MatchOutcome.Rejected, _matching.Evaluate("Brot", key).Outcome);
    }

    [Theory]
    [InlineData("nicht Kaffee")]
    [InlineData("auf keinen Fall Kaffee")]
    [InlineData("keinen Kaffee")]
    [InlineData("nie Kaffee")]
    public void NegatedAcceptedAnswers_FlipToRejected(string input) =>
        Assert.Equal(MatchOutcome.Rejected, _matching.Evaluate(input, new AnswerKey(["Kaffee"], ["Tee"])).Outcome);

    [Fact]
    public void NegatedWrongAnswer_IsNoSignalSoTheLaterRightAnswerDecides() =>
        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate("nicht Tee sondern Kaffee", new AnswerKey(["Kaffee"], ["Tee"])).Outcome);

    [Theory]
    [InlineData("ja", AnswerPolarity.Yes)]
    [InlineData("Jawohl!", AnswerPolarity.Yes)]
    [InlineData("doch", AnswerPolarity.Yes)]
    [InlineData("nein", AnswerPolarity.No)]
    [InlineData("nee", AnswerPolarity.No)]
    [InlineData("nicht", AnswerPolarity.No)]
    [InlineData("kein", AnswerPolarity.No)]
    [InlineData("keine Ahnung, eher nicht", AnswerPolarity.No)]
    [InlineData("ich trinke keinen Kaffee", AnswerPolarity.No)]
    [InlineData("keiner", AnswerPolarity.No)]
    [InlineData("nie", AnswerPolarity.No)]
    [InlineData("niemals", AnswerPolarity.No)]
    [InlineData("ich glaube nicht", AnswerPolarity.No)]
    [InlineData("Auf keinen Fall!", AnswerPolarity.No)]
    [InlineData("stimmt nicht", AnswerPolarity.No)]
    [InlineData("gar nicht", AnswerPolarity.No)]
    [InlineData("das ist nicht richtig", AnswerPolarity.No)]
    [InlineData("das ist nicht falsch", AnswerPolarity.Yes)]
    [InlineData("vielleicht", AnswerPolarity.None)]
    public void Polarity_RecognizesGermanYesAndNegationPatterns(string input, AnswerPolarity expected) =>
        Assert.Equal(expected, _matching.DetectPolarity(input));

    [Theory]
    [InlineData("ich glaube nicht, oder doch, eigentlich schon", AnswerPolarity.Yes)]
    [InlineData("ja, nein, doch nicht", AnswerPolarity.No)]
    [InlineData("nein, doch, ja", AnswerPolarity.Yes)]
    [InlineData("ja, ja, auf keinen Fall", AnswerPolarity.No)]
    public void ContradictoryInput_TheLastClearSignalWordDecides(string input, AnswerPolarity expected) =>
        Assert.Equal(expected, _matching.DetectPolarity(input));

    [Fact]
    public void YesNoQuestions_MatchRejectOrStayUnknown()
    {
        var key = AnswerKey.YesNo(expectedYes: true);

        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate("ja freilich", key).Outcome);
        Assert.Equal(MatchOutcome.Rejected, _matching.Evaluate("glaube nicht", key).Outcome);
        Assert.Equal(MatchOutcome.Unknown, _matching.Evaluate("hmm", key).Outcome);
    }

    [Theory]
    [InlineData("drei", "3")]
    [InlineData("3", "drei")]
    [InlineData("eins", "1")]
    [InlineData("eine", "1")]
    [InlineData("zwo", "2")]
    [InlineData("fünf", "5")]
    [InlineData("zwölf", "12")]
    [InlineData("einundzwanzig", "21")]
    [InlineData("dreißig", "30")]
    [InlineData("hundert", "100")]
    [InlineData("es war eine drei", "3")]
    [InlineData("vier sieben zwei", "472")]
    [InlineData("47-2", "472")]
    public void Numbers_MatchDigitsAndGermanNumberWordsAlike(string input, string accepted) =>
        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate(input, AnswerKey.Of(accepted)).Outcome);

    [Fact]
    public void Numbers_SeveralDiceMatchInAnyOrderWhenAllowed()
    {
        var key = new AnswerKey(["3 5"], IgnoreOrder: true);

        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate("drei und fünf", key).Outcome);
        Assert.Equal(MatchOutcome.Matched, _matching.Evaluate("fünf, drei", key).Outcome);
        Assert.Equal(MatchOutcome.Rejected, _matching.Evaluate("drei und vier", key).Outcome);
    }

    [Theory]
    [InlineData("drei, nein, fünf", new[] { 5 })]
    [InlineData("nicht drei sondern fünf", new[] { 5 })]
    [InlineData("eine fünf und eine zwei", new[] { 5, 2 })]
    [InlineData("1 2 3", new[] { 1, 2, 3 })]
    public void ExtractNumbers_DropsNegatedAndCorrectedNumbers(string input, int[] expected) =>
        Assert.Equal(expected, _matching.ExtractNumbers(input));

    [Fact]
    public void Numbers_AWrongNumberIsRejectedAndNoNumberIsUnknown()
    {
        Assert.Equal(MatchOutcome.Rejected, _matching.Evaluate("vier", AnswerKey.Of("3")).Outcome);
        Assert.Equal(MatchOutcome.Unknown, _matching.Evaluate("weiß nicht mehr", AnswerKey.Of("3")).Outcome);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bla blubb")]
    public void UnclearInput_IsUnknown(string input) =>
        Assert.Equal(MatchOutcome.Unknown, _matching.Evaluate(input, new AnswerKey(["Kaffee"], ["Tee"])).Outcome);

    [Fact]
    public async Task AiFallback_IsNotAskedWhenTheDeterministicMatchingDecides()
    {
        await _matching.MatchAsync("Kaffee", AnswerKey.Of("Kaffee"));
        await _matching.MatchAsync("Tee", new AnswerKey(["Kaffee"], ["Tee"]));
        await _matching.MatchItemsAsync("Elefant", [AnswerKey.Of("Elefant")], [], ItemOrder.Any);

        Assert.Empty(_ai.Contexts);
    }

    [Fact]
    public async Task AiFallback_IsAskedOnlyForUnknownInputAndItsRephrasingIsMatchedDeterministically()
    {
        _ai.Answer = "Kaffee";

        var result = await _matching.MatchAsync("so ein schwarzes heißes Getränk", new AnswerKey(["Kaffee"], ["Tee"], Question: "Was trinkst du?"));

        var context = Assert.Single(_ai.Contexts);
        Assert.Equal("Was trinkst du?", context.Question);
        Assert.Equal(["Kaffee", "Tee"], context.Candidates);
        Assert.Equal(MatchOutcome.Matched, result.Outcome);
        Assert.True(result.ResolvedByAi);
    }

    [Fact]
    public async Task UnknownInput_StaysUnknownWithTheDefaultFallbackAndIsDiscarded()
    {
        var matching = new MatchingService(new NoOpUnknownMatchAiFallback(), NullLogger<MatchingService>.Instance);

        var result = await matching.MatchAsync("bla blubb", AnswerKey.Of("Kaffee"));

        Assert.Equal(MatchOutcome.Unknown, result.Outcome);
        Assert.False(result.IsMatch);
    }

    [Fact]
    public async Task AiFallback_FailureLeavesTheInputUnknown()
    {
        _ai.Failure = new InvalidOperationException("offline");

        var result = await _matching.MatchAsync("bla blubb", AnswerKey.Of("Kaffee"));

        Assert.Equal(MatchOutcome.Unknown, result.Outcome);
    }

    [Fact]
    public void Items_CountTheRememberedSymbolsInAnyOrder()
    {
        var expected = new[] { AnswerKey.Of("Elefant"), AnswerKey.Of("Biene") };
        var others = new[] { AnswerKey.Of("Hund"), AnswerKey.Of("Pferd") };

        Assert.Equal((MatchOutcome.Matched, 2), Pair(_matching.EvaluateItems("Biene und Elefant", expected, others, ItemOrder.Any)));
        Assert.Equal((MatchOutcome.Rejected, 1), Pair(_matching.EvaluateItems("Elefant und Hund", expected, others, ItemOrder.Any)));
        Assert.Equal((MatchOutcome.Rejected, 1), Pair(_matching.EvaluateItems("Elefant, nein, Pferd und Biene", expected, others, ItemOrder.Any)));
        Assert.Equal((MatchOutcome.Unknown, 0), Pair(_matching.EvaluateItems("keine Ahnung", expected, others, ItemOrder.Any)));
    }

    [Fact]
    public void Items_CountDiceAsAMultisetAndCombinationsByPosition()
    {
        var dice = new[] { AnswerKey.Of("3"), AnswerKey.Of("3"), AnswerKey.Of("6") };
        var digits = new[] { AnswerKey.Of("4"), AnswerKey.Of("7"), AnswerKey.Of("2") };

        Assert.Equal(3, _matching.EvaluateItems("sechs, drei und drei", dice, [], ItemOrder.Any).Hits);
        Assert.Equal(2, _matching.EvaluateItems("drei sechs", dice, [], ItemOrder.Any).Hits);
        Assert.Equal(3, _matching.EvaluateItems("472", digits, [], ItemOrder.Ordered).Hits);
        Assert.Equal(2, _matching.EvaluateItems("4 1 2", digits, [], ItemOrder.Ordered).Hits);
    }

    private static (MatchOutcome, int) Pair(ListMatchResult result) => (result.Outcome, result.Hits);

    private sealed class RecordingAiFallback : IUnknownMatchAiFallback
    {
        public List<UnknownMatchContext> Contexts { get; } = [];

        public string? Answer { get; set; }

        public Exception? Failure { get; set; }

        public Task<string?> TryRephraseAsync(UnknownMatchContext context, CancellationToken cancellationToken = default)
        {
            Contexts.Add(context);
            return Failure is null ? Task.FromResult(Answer) : Task.FromException<string?>(Failure);
        }
    }
}
