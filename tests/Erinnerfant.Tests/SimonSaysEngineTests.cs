using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

/// <summary>Covers the levels, sequences, scoring and briefing of "Klangfolge" (Simon-Says, issue #46).</summary>
public class SimonSaysEngineTests
{
    [Fact]
    public void Catalog_HasTenLevelsScalingOnlyBySequenceLengthFromOneToTen()
    {
        Assert.Equal(10, SimonSaysLevelCatalog.MaxLevel);
        Assert.Equal(10, SimonSaysLevelCatalog.StandardLevelCount);
        Assert.Equal(Enumerable.Range(1, 10), SimonSaysLevelCatalog.Levels.Select(l => l.Level));
        Assert.Equal(Enumerable.Range(1, 10), SimonSaysLevelCatalog.Levels.Select(l => l.SequenceLength));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Catalog_RejectsUnknownLevels(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SimonSaysLevelCatalog.Get(level));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SimonSaysEngine().CreateRound(level));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void CreateRound_PlaysThreeDistinctSequencesOfTheLevelLengthWithoutRepeatedPads(int level)
    {
        var round = new SimonSaysEngine().CreateRound(level);

        Assert.Equal(level, round.Level.Level);
        Assert.Equal(SimonSaysLevel.SequencesPerRound, round.Sequences.Count);
        Assert.All(round.Sequences, s => Assert.Equal(level, s.Count));
        Assert.All(round.Sequences, s => Assert.All(s.Zip(s.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second)));
        Assert.Equal(round.Sequences.Count, round.Sequences.Select(s => string.Join(',', s)).Distinct().Count());
    }

    [Fact]
    public void CreateRound_IsDeterministicPerLevel()
    {
        var engine = new SimonSaysEngine();

        foreach (var level in SimonSaysLevelCatalog.Levels)
        {
            var first = engine.CreateRound(level.Level).Sequences;
            var second = engine.CreateRound(level.Level).Sequences;
            Assert.Equal(first.Select(s => s.ToArray()), second.Select(s => s.ToArray()));
        }

        Assert.NotEqual(engine.CreateRound(9).Sequences[0], engine.CreateRound(10).Sequences[0].Take(9));
    }

    [Fact]
    public void Level3_PlaysTheFixedSequences()
    {
        var sequences = new SimonSaysEngine().CreateRound(3).Sequences;
        var again = SimonSaysRound.Create(SimonSaysLevelCatalog.Get(3)).Sequences;

        Assert.Equal(sequences.Select(s => string.Join(',', s)), again.Select(s => string.Join(',', s)));
        Assert.Equal(46_003, SimonSaysLevelCatalog.SeedFor(3));
    }

    [Fact]
    public void Definition_ScoresAuditoryWorkingMemoryAndWeighsProcessingSpeedRightAfterStartampel()
    {
        var definition = QuizCatalog.Get(QuizType.SimonSays);

        Assert.Equal(CognitiveDimension.AuditoryWorkingMemory, definition.Dimension);
        Assert.Equal(CognitiveDimension.Reaction, definition.SecondaryDimension);
        Assert.Equal([CognitiveDimension.AuditoryWorkingMemory, CognitiveDimension.Reaction], definition.Dimensions);
        Assert.Equal((10, 10), (definition.StandardLevelCount, definition.MaxLevel));
        Assert.Equal(QuizType.SimonSays, QuizCatalog.All[QuizCatalog.All.ToList().FindIndex(d => d.QuizType == QuizType.Stroop) + 1].QuizType);
        Assert.Equal(5, (int)QuizType.SimonSays);
        Assert.Equal(5, (int)CognitiveDimension.AuditoryWorkingMemory);
        Assert.Equal([CognitiveDimension.ExecutiveControl], QuizCatalog.Get(QuizType.Stroop).Dimensions);
    }

    [Fact]
    public void DifficultyJump_IsOnlyTheFirstLevelBeyondTheComfortableSpan()
    {
        Assert.Equal([5], SimonSaysLevelCatalog.Levels.Where(l => SimonSaysLevelCatalog.IsDifficultyJump(l.Level)).Select(l => l.Level));
    }

    [Fact]
    public void Briefing_NamesTheToneCountAndTheCalmReplay()
    {
        Assert.Equal(
            "Ein Knopf leuchtet und spielt einen Ton. Tippe danach auf denselben Knopf. Es gibt 3 Folgen. Bei einem Fehler hörst du die Folge in Ruhe noch einmal.",
            SimonSaysBriefing.For(SimonSaysLevelCatalog.Get(1)));
        Assert.StartsWith("Die Knöpfe leuchten nacheinander und spielen 4 Töne.", SimonSaysBriefing.For(SimonSaysLevelCatalog.Get(4)), StringComparison.Ordinal);
        Assert.StartsWith(AppResources.LevelBriefingHarderNotice, SimonSaysBriefing.For(SimonSaysLevelCatalog.Get(5)), StringComparison.Ordinal);
    }

    [Fact]
    public void EveryPad_HasItsOwnNameToneAndClip()
    {
        Assert.Equal(4, SimonSaysRound.Pads.Distinct().Count());
        Assert.Equal(4, SimonSaysRound.Pads.Select(SimonSaysBriefing.ToneOf).Distinct().Count());
        Assert.Equal(
            ["games/sounds/simon_c4.ogg", "games/sounds/simon_e4.ogg", "games/sounds/simon_g4.ogg", "games/sounds/simon_c5.ogg"],
            SimonSaysRound.Pads.Select(GameArt.SimonSaysTone));
    }

    [Fact]
    public void EveryToneClip_IsBundled()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        Assert.All(SimonSaysRound.Pads, p => Assert.True(File.Exists(Path.Combine(root, "Resources", "Raw", GameArt.SimonSaysTone(p))), GameArt.SimonSaysTone(p)));
        Assert.True(File.Exists(Path.Combine(root, "Resources", "Raw", GameArt.SimonSaysTile)));
        Assert.True(File.Exists(Path.Combine(root, "Resources", "Raw", GameArt.MusicGardenBackground)));
    }

    [Fact]
    public void Scoring_GivesFullPointsForFastFirstTries()
    {
        var level = SimonSaysLevelCatalog.Get(4);
        var results = Enumerable.Range(0, 3).Select(i => Solved(i, 4, 1, TimeSpan.FromMilliseconds(800))).ToList();

        var score = SimonSaysScoring.Calculate(level, results);

        Assert.Equal(100, score.ScoreValue);
        Assert.Equal(1, score.Accuracy);
    }

    [Fact]
    public void Scoring_WeighsReplaysSlowTapsAndPartialSequences()
    {
        var level = SimonSaysLevelCatalog.Get(4);
        var results = new List<SimonSaysSequenceResult>
        {
            Solved(0, 4, 1, TimeSpan.FromMilliseconds(2200)),
            Solved(1, 4, 2, TimeSpan.FromMilliseconds(2200)),
            new(2, 4, 2, IsSolved: false, CorrectTaps: 2, AverageTapTime: null)
        };

        var score = SimonSaysScoring.Calculate(level, results);
        var summary = SimonSaysScoring.Summarize(results);

        // Memory (1 + 0.6 + 0.3 * 2/4) / 3 = 0.5833; speed 1.1 / 2.2 = 0.5 at an accuracy of 2/3.
        Assert.Equal(52.1, score.ScoreValue);
        Assert.Equal(2d / 3, score.Accuracy, 3);
        Assert.Equal((2, 3, 1), (summary.Solved, summary.Total, summary.SolvedAtFirstTry));
    }

    [Fact]
    public void Scoring_NeedsOneResultPerSequence()
    {
        Assert.Throws<ArgumentException>(() => SimonSaysScoring.Calculate(SimonSaysLevelCatalog.Get(1), [Solved(0, 1, 1, TimeSpan.FromSeconds(1))]));
    }

    [Fact]
    public async Task AdaptiveEngine_OffersKlangfolgeMoreOftenWhenItsDimensionsAreWeak()
    {
        await using var db = new TestDatabase();
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));
        foreach (var (dimension, value) in new[] { (CognitiveDimension.ExecutiveControl, 90d), (CognitiveDimension.AuditoryWorkingMemory, 20d), (CognitiveDimension.Reaction, 30d) })
        {
            await db.Scores.AddScoreAsync(new ScoreEntry
            {
                Id = Guid.NewGuid(),
                ScoreValue = value,
                CognitiveDimension = dimension,
                SourceType = ScoreSourceType.Quiz,
                QuizType = dimension == CognitiveDimension.ExecutiveControl ? QuizType.Stroop : QuizType.SimonSays,
                DifficultyLevel = 1,
                RecordedAtUtc = time.GetUtcNow().UtcDateTime.AddHours(-1),
                IsCompleted = true
            });
        }

        // Weights: Startampel 110 - 90 = 20, Klangfolge 110 - 25 = 85; a pick at 0.3 of 105 falls into Klangfolge.
        var adaptive = new AdaptiveEngine(db.Scores, db.QuizControls, new FixedRandomProvider(0.3), time);

        Assert.Equal(QuizType.SimonSays, await adaptive.ChooseQuizTypeAsync([QuizType.Stroop, QuizType.SimonSays]));
    }

    private static SimonSaysSequenceResult Solved(int index, int length, int attempts, TimeSpan perTap) =>
        new(index, length, attempts, IsSolved: true, length, perTap);
}
