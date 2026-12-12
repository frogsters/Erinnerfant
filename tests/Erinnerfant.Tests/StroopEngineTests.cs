using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

/// <summary>Covers the fixed levels, the deterministic tasks and the scoring of "Startampel" (issue #45).</summary>
public class StroopEngineTests
{
    public static TheoryData<int> AllLevels() => new(Enumerable.Range(1, 10));

    [Fact]
    public void Catalog_HasTenFixedLevels()
    {
        Assert.Equal(10, StroopLevelCatalog.MaxLevel);
        Assert.Equal(10, StroopLevelCatalog.StandardLevelCount);
        Assert.Equal(Enumerable.Range(1, 10), StroopLevelCatalog.Levels.Select(l => l.Level));
        Assert.Throws<ArgumentOutOfRangeException>(() => StroopLevelCatalog.Get(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => StroopLevelCatalog.Get(11));
    }

    [Fact]
    public void Difficulty_RisesWithFasterAnswersMoreTrapsAndChangingLights()
    {
        var levels = StroopLevelCatalog.Levels;
        for (var i = 1; i < levels.Count; i++)
        {
            Assert.True(levels[i].ResponseWindow < levels[i - 1].ResponseWindow);
            Assert.True(levels[i].LightInterval <= levels[i - 1].LightInterval);
            Assert.True(levels[i].IncongruentCount >= levels[i - 1].IncongruentCount);
            Assert.True(levels[i].SameColorTrapCount >= levels[i - 1].SameColorTrapCount);
            Assert.True(levels[i].MinLights <= levels[i - 1].MinLights);
            Assert.True((double)levels[i].IncongruentCount / levels[i].TrialCount >= (double)levels[i - 1].IncongruentCount / levels[i - 1].TrialCount);
        }

        Assert.All(levels, l => Assert.Equal(StroopLevel.GantryLights, l.MaxLights));
        Assert.All(levels.Take(3), l => Assert.False(l.HasVaryingLights));
        Assert.True(levels[^1].HasVaryingLights);
        Assert.Equal(1, levels[^1].MinLights);
        Assert.True(levels[0].ResponseWindow >= TimeSpan.FromSeconds(5));
        Assert.True(levels[^1].ResponseWindow >= TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void DifficultyJumps_AreTheChangingLightsAndTheShuffledButtons()
    {
        Assert.Equal([4, 6], Enumerable.Range(1, 10).Where(StroopLevelCatalog.IsDifficultyJump));
    }

    [Theory]
    [MemberData(nameof(AllLevels))]
    public void Rounds_AreDeterministicPerLevel(int level)
    {
        var engine = new StroopEngine();

        var first = engine.CreateRound(level).Trials;
        var second = engine.CreateRound(level).Trials;

        Assert.Equal(
            first.Select(t => (t.Word, t.Ink, t.Lights, string.Join(',', t.Buttons), t.IsSameColorTrap)),
            second.Select(t => (t.Word, t.Ink, t.Lights, string.Join(',', t.Buttons), t.IsSameColorTrap)));
    }

    [Theory]
    [MemberData(nameof(AllLevels))]
    public void Rounds_MatchTheLevelExactly(int level)
    {
        var parameters = StroopLevelCatalog.Get(level);
        var trials = new StroopEngine().CreateRound(level).Trials;

        Assert.Equal(parameters.TrialCount, trials.Count);
        Assert.Equal(Enumerable.Range(0, trials.Count), trials.Select(t => t.Index));
        Assert.True(trials[0].IsCongruent);
        Assert.Equal(parameters.IncongruentCount, trials.Count(t => !t.IsCongruent));
        Assert.Equal(parameters.SameColorTrapCount, trials.Count(t => t.IsSameColorTrap));
        for (var i = 1; i < trials.Count; i++)
        {
            Assert.NotEqual(trials[i - 1].Ink, trials[i].Ink);
            var namesPreviousInk = !trials[i].IsCongruent && trials[i].Word == trials[i - 1].Ink;
            Assert.Equal(trials[i].IsSameColorTrap, namesPreviousInk);
        }

        Assert.All(trials, t => Assert.InRange(t.Lights, parameters.MinLights, parameters.MaxLights));
        Assert.All(trials, t => Assert.Equal(StroopRound.Colors.Order(), t.Buttons.Order()));
        if (!parameters.ShufflesButtons)
        {
            Assert.All(trials, t => Assert.Equal(StroopRound.Colors, t.Buttons));
        }
    }

    [Fact]
    public void LaterLevels_ChangeTheNumberOfLightsAndTheButtonOrder()
    {
        var trials = new StroopEngine().CreateRound(10).Trials;

        Assert.True(trials.Select(t => t.Lights).Distinct().Count() > 1);
        Assert.True(trials.Select(t => string.Join(',', t.Buttons)).Distinct().Count() > 1);
        Assert.All(new StroopEngine().CreateRound(1).Trials, t => Assert.Equal(5, t.Lights));
    }

    [Fact]
    public void QuizCatalog_KnowsStartampelAsExecutiveControlAfterDurchgeruettelt()
    {
        var types = QuizCatalog.All.Select(d => d.QuizType).ToList();

        Assert.Equal(types.IndexOf(QuizType.DiceQuiz) + 1, types.IndexOf(QuizType.Stroop));
        Assert.Equal(CognitiveDimension.ExecutiveControl, QuizCatalog.Get(QuizType.Stroop).Dimension);
        Assert.Equal(10, QuizCatalog.Get(QuizType.Stroop).MaxLevel);
        Assert.Equal(4, (int)QuizType.Stroop);
        Assert.Equal(4, (int)CognitiveDimension.ExecutiveControl);
    }

    [Fact]
    public void Scoring_GivesFullPointsForFastRightAnswers()
    {
        var level = StroopLevelCatalog.Get(1);
        var answers = Answer(level, _ => true, TimeSpan.FromMilliseconds(800));

        var score = StroopScoring.Calculate(level, answers);

        Assert.Equal(100, score.ScoreValue);
        Assert.Equal(1, score.Accuracy);
    }

    [Fact]
    public void Scoring_WeighsIncongruentMistakesDoubleAndCountsTimeoutsAsWrong()
    {
        var level = StroopLevelCatalog.Get(5);
        var trials = StroopRound.Create(level).Trials;
        var congruentMiss = trials.First(t => t.IsCongruent).Index;
        var incongruentMiss = trials.First(t => !t.IsCongruent).Index;
        var reaction = level.ReferenceReactionTime;

        var missCongruent = StroopScoring.Calculate(level, Answer(level, t => t.Index != congruentMiss, reaction));
        var missIncongruent = StroopScoring.Calculate(level, Answer(level, t => t.Index != incongruentMiss, reaction));
        var timeouts = StroopScoring.Calculate(level, trials.Select(t => new StroopAnswer(t, null, null)).ToList());

        Assert.True(missIncongruent.ScoreValue < missCongruent.ScoreValue);
        Assert.Equal(0, timeouts.ScoreValue);
        Assert.Equal(0, timeouts.Accuracy);
    }

    [Fact]
    public void Scoring_RewardsFasterReactions()
    {
        var level = StroopLevelCatalog.Get(3);

        var fast = StroopScoring.Calculate(level, Answer(level, _ => true, level.ReferenceReactionTime));
        var slow = StroopScoring.Calculate(level, Answer(level, _ => true, level.ReferenceReactionTime * 2));

        Assert.Equal(100, fast.ScoreValue);
        Assert.Equal(87.5, slow.ScoreValue);
        Assert.Throws<ArgumentException>(() => StroopScoring.Calculate(level, []));
    }

    [Fact]
    public void Summary_CountsRightAnswersTimeoutsAndTheMeanReaction()
    {
        var trials = StroopRound.Create(StroopLevelCatalog.Get(1)).Trials;
        var answers = new List<StroopAnswer>
        {
            new(trials[0], trials[0].Ink, TimeSpan.FromSeconds(1)),
            new(trials[1], trials[1].Ink, TimeSpan.FromSeconds(2)),
            new(trials[2], null, null),
            new(trials[3], StroopRound.Colors.First(c => c != trials[3].Ink), TimeSpan.FromSeconds(1))
        };

        var summary = StroopScoring.Summarize(answers);

        Assert.Equal((2, 4, 1), (summary.Correct, summary.Total, summary.Timeouts));
        Assert.Equal(TimeSpan.FromSeconds(1.5), summary.AverageReactionTime);
        Assert.Equal(0.5, summary.Accuracy);
    }

    [Fact]
    public void Briefing_NamesTheRuleTheTasksAndTheNewDifficulty()
    {
        var first = StroopBriefing.For(StroopLevelCatalog.Get(1));
        var sixth = StroopBriefing.For(StroopLevelCatalog.Get(6));

        Assert.Contains("nicht die Farbe, die es nennt", first, StringComparison.Ordinal);
        Assert.Contains("8 Wörter", first, StringComparison.Ordinal);
        Assert.DoesNotContain("Jetzt wird es schwieriger", first, StringComparison.Ordinal);
        Assert.StartsWith("Jetzt wird es schwieriger:", sixth, StringComparison.Ordinal);
        Assert.Contains("Farbknöpfe wechseln", sixth, StringComparison.Ordinal);
        Assert.Equal("Grün", StroopBriefing.NameOf(StroopColor.Green));
    }

    private static List<StroopAnswer> Answer(StroopLevel level, Func<StroopTrial, bool> isRight, TimeSpan reaction) =>
        StroopRound.Create(level).Trials
            .Select(t => new StroopAnswer(t, isRight(t) ? t.Ink : StroopRound.Colors.First(c => c != t.Ink), reaction))
            .ToList();
}
