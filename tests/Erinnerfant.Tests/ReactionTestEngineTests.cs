using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

/// <summary>Covers the fixed levels, the deterministic trials, the board geometry and the scoring of "Blitzschnell" (issue #47).</summary>
public class ReactionTestEngineTests
{
    public static TheoryData<int> AllLevels() => new(Enumerable.Range(1, 10));

    [Fact]
    public void Catalog_HasTenFixedLevels()
    {
        Assert.Equal(10, ReactionTestLevelCatalog.MaxLevel);
        Assert.Equal(10, ReactionTestLevelCatalog.StandardLevelCount);
        Assert.Equal(Enumerable.Range(1, 10), ReactionTestLevelCatalog.Levels.Select(l => l.Level));
        Assert.Throws<ArgumentOutOfRangeException>(() => ReactionTestLevelCatalog.Get(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ReactionTestLevelCatalog.Get(11));
    }

    [Fact]
    public void Difficulty_RisesWithSmallerFieldsLongerWaitsShorterAnswerTimesAndMoreFlashes()
    {
        var levels = ReactionTestLevelCatalog.Levels;
        for (var i = 1; i < levels.Count; i++)
        {
            Assert.True(levels[i].TargetSize < levels[i - 1].TargetSize);
            Assert.True(levels[i].MaxWait >= levels[i - 1].MaxWait);
            Assert.True(levels[i].MinWait >= levels[i - 1].MinWait);
            Assert.True(levels[i].ResponseWindow <= levels[i - 1].ResponseWindow);
            Assert.True(levels[i].ReferenceReactionTime < levels[i - 1].ReferenceReactionTime);
            Assert.True(levels[i].DistractorCount >= levels[i - 1].DistractorCount);
            Assert.True(levels[i].TrialCount >= levels[i - 1].TrialCount);
        }

        Assert.All(levels, l => Assert.True(l.DistractorCount <= l.TrialCount / 2));
        Assert.All(levels, l => Assert.True(l.TargetSize >= 0.15, "The field stays large enough for seniors."));
        Assert.All(levels, l => Assert.True(l.ResponseWindow >= TimeSpan.FromSeconds(1.5)));
        Assert.All(levels.Take(3), l => Assert.False(l.MovesTarget));
        Assert.All(levels.Take(5), l => Assert.False(l.HasDistractors));
    }

    [Fact]
    public void DifficultyJumps_AreTheMovingFieldAndTheFlashes()
    {
        Assert.Equal([4, 6], Enumerable.Range(1, 10).Where(ReactionTestLevelCatalog.IsDifficultyJump));
    }

    [Theory]
    [MemberData(nameof(AllLevels))]
    public void Rounds_AreDeterministicPerLevel(int level)
    {
        var engine = new ReactionTestEngine();

        Assert.Equal(engine.CreateRound(level).Trials, engine.CreateRound(level).Trials);
    }

    [Theory]
    [MemberData(nameof(AllLevels))]
    public void Rounds_MatchTheLevelExactly(int level)
    {
        var parameters = ReactionTestLevelCatalog.Get(level);
        var trials = new ReactionTestEngine().CreateRound(level).Trials;

        Assert.Equal(parameters.TrialCount, trials.Count);
        Assert.Equal(Enumerable.Range(0, trials.Count), trials.Select(t => t.Index));
        Assert.Equal(parameters.DistractorCount, trials.Count(t => t.HasFlash));
        Assert.False(trials[0].HasFlash);
        Assert.All(trials, t => Assert.InRange(t.Wait, parameters.MinWait, parameters.MaxWait));
        Assert.All(trials, t => Assert.Equal(0, t.Wait.Milliseconds % 100));
        Assert.All(trials, t => Assert.InRange(t.TargetX, 0, 1));
        Assert.All(trials, t => Assert.InRange(t.TargetY, 0, 1));
        for (var i = 1; i < trials.Count; i++)
        {
            Assert.True((trials[i].Wait - trials[i - 1].Wait).Duration() >= ReactionTestRound.MinWaitChange);
        }

        foreach (var trial in trials.Where(t => t.HasFlash))
        {
            var flash = trial.Flash!;
            Assert.True(flash.Offset > TimeSpan.Zero);
            Assert.True(flash.Offset + parameters.FlashDuration + ReactionTestRound.MinGapAfterFlash <= trial.Wait);
            Assert.NotEqual((trial.TargetX, trial.TargetY), (flash.X, flash.Y));
        }

        if (!parameters.MovesTarget)
        {
            Assert.All(trials, t => Assert.Equal((0.5, 0.5), (t.TargetX, t.TargetY)));
        }
    }

    [Fact]
    public void MovingLevels_ShowTheFieldClearlySomewhereElse()
    {
        var trials = new ReactionTestEngine().CreateRound(10).Trials;

        Assert.True(trials.Select(t => (t.TargetX, t.TargetY)).Distinct().Count() > 3);
        Assert.True(trials.Select(t => t.Wait).Distinct().Count() > 3);
    }

    [Fact]
    public void QuizCatalog_KnowsBlitzschnellAsReactionAfterKlangfolge()
    {
        var types = QuizCatalog.All.Select(d => d.QuizType).ToList();

        Assert.Equal(types.IndexOf(QuizType.SimonSays) + 1, types.IndexOf(QuizType.ReactionTest));
        Assert.Equal(CognitiveDimension.Reaction, QuizCatalog.Get(QuizType.ReactionTest).Dimension);
        Assert.Equal(10, QuizCatalog.Get(QuizType.ReactionTest).MaxLevel);
        Assert.Equal(6, (int)QuizType.ReactionTest);
        Assert.Equal(0, (int)CognitiveDimension.Reaction);
    }

    [Fact]
    public void Briefing_NamesTheNewDifficulty()
    {
        Assert.DoesNotContain("Viereck", ReactionTestBriefing.For(ReactionTestLevelCatalog.Get(1)), StringComparison.Ordinal);
        Assert.Contains("wechselnden Stellen", ReactionTestBriefing.For(ReactionTestLevelCatalog.Get(4)), StringComparison.Ordinal);
        Assert.Contains("gelbes Viereck", ReactionTestBriefing.For(ReactionTestLevelCatalog.Get(6)), StringComparison.Ordinal);
        Assert.Contains("6-mal", ReactionTestBriefing.For(ReactionTestLevelCatalog.Get(1)), StringComparison.Ordinal);
    }

    [Fact]
    public void Scoring_GivesFullPointsForFastHits()
    {
        var level = ReactionTestLevelCatalog.Get(1);
        var answers = Answers(level, _ => TimeSpan.FromMilliseconds(400));

        var score = ReactionTestScoring.Calculate(level, answers, earlyTaps: 0);

        Assert.Equal(100, score.ScoreValue);
        Assert.Equal(1, score.Accuracy);
    }

    [Fact]
    public void Scoring_RewardsFasterReactions()
    {
        var level = ReactionTestLevelCatalog.Get(3);

        var slow = ReactionTestScoring.Calculate(level, Answers(level, _ => TimeSpan.FromMilliseconds(1800)), 0).ScoreValue;
        var fast = ReactionTestScoring.Calculate(level, Answers(level, _ => TimeSpan.FromMilliseconds(950)), 0).ScoreValue;

        Assert.True(fast > slow);
        Assert.Equal(70, slow);
    }

    [Fact]
    public void Scoring_CostsOnlyAFewCappedPointsForEarlyTaps()
    {
        var level = ReactionTestLevelCatalog.Get(1);
        var answers = Answers(level, _ => TimeSpan.FromMilliseconds(400));

        Assert.Equal(96, ReactionTestScoring.Calculate(level, answers, 2).ScoreValue);
        Assert.Equal(90, ReactionTestScoring.Calculate(level, answers, 40).ScoreValue);
    }

    [Fact]
    public void Scoring_CountsTimeoutsAsMisses()
    {
        var level = ReactionTestLevelCatalog.Get(1);
        var answers = Answers(level, t => t.Index % 2 == 0 ? TimeSpan.FromMilliseconds(500) : null);

        var score = ReactionTestScoring.Calculate(level, answers, 0);
        var summary = ReactionTestScoring.Summarize(answers, 1);

        Assert.Equal(0.5, score.Accuracy);
        Assert.Equal(50, score.ScoreValue);
        Assert.Equal((3, 6, 3, 1), (summary.Hits, summary.Total, summary.Timeouts, summary.EarlyTaps));
        Assert.Equal(TimeSpan.FromMilliseconds(500), summary.AverageReactionTime);
        Assert.Equal(0, ReactionTestScoring.Calculate(level, Answers(level, _ => null), 0).ScoreValue);
        Assert.Throws<ArgumentException>(() => ReactionTestScoring.Calculate(level, answers.Take(2).ToList(), 0));
    }

    [Fact]
    public void Geometry_KeepsTheFieldOnTheBoardAndForgivesSlightlyOffTaps()
    {
        var (x, y, r) = ReactionBoardGeometry.Place(400, 600, 0.5, 0.5, 0.4);
        Assert.Equal((200, 300, 80), (x, y, r));

        var corner = ReactionBoardGeometry.Place(400, 600, 1, 0, 0.4);
        Assert.Equal((320, 80), (corner.CenterX, corner.CenterY));

        Assert.True(ReactionBoardGeometry.Hits(400, 600, 0.5, 0.5, 0.4, 200, 300));
        Assert.True(ReactionBoardGeometry.Hits(400, 600, 0.5, 0.5, 0.4, 290, 300));
        Assert.False(ReactionBoardGeometry.Hits(400, 600, 0.5, 0.5, 0.4, 300, 300));
        Assert.False(ReactionBoardGeometry.Hits(0, 0, 0.5, 0.5, 0.4, 0, 0));
    }

    [Fact]
    public void GoTone_IsABundledShortVorbisClip()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Sounds", Path.GetFileName(GameArt.ReactionGoTone));
        var bytes = File.ReadAllBytes(file);

        Assert.Equal("games/sounds/reaction_go.ogg", GameArt.ReactionGoTone);
        Assert.InRange(bytes.Length, 1000, 20_000);
        Assert.Equal("OggS", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.True(bytes.AsSpan().IndexOf("vorbis"u8) > 0);
    }

    private static List<ReactionTestAnswer> Answers(ReactionTestLevel level, Func<ReactionTestTrial, TimeSpan?> time) =>
        ReactionTestRound.Create(level).Trials.Select(t => new ReactionTestAnswer(t, time(t))).ToList();
}
