using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers the fixed levels, the templates, the stroke evaluation and the scoring of "Malstunde" (issue #48).</summary>
public sealed class DrawingGameEngineTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly DrawingGameEngine _engine;

    public DrawingGameEngineTests()
    {
        _engine = new DrawingGameEngine(_db.DrawingRounds, new ManualTimeProvider(Now));
    }

    public static TheoryData<int> AllLevels() => new(Enumerable.Range(1, 10));

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public void Catalog_HasTenFixedLevels()
    {
        Assert.Equal(10, DrawingLevelCatalog.MaxLevel);
        Assert.Equal(10, DrawingLevelCatalog.StandardLevelCount);
        Assert.Equal(Enumerable.Range(1, 10), DrawingLevelCatalog.Levels.Select(l => l.Level));
        Assert.Throws<ArgumentOutOfRangeException>(() => DrawingLevelCatalog.Get(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => DrawingLevelCatalog.Get(11));
    }

    [Fact]
    public void Difficulty_StartsWithACircleAndEndsWithAHouseFromMemory()
    {
        var levels = DrawingLevelCatalog.Levels;

        Assert.Equal(DrawingFigure.Circle, levels[0].Figure);
        Assert.Equal([DrawingFigure.Circle, DrawingFigure.Square, DrawingFigure.Triangle], levels.Take(3).Select(l => l.Figure));
        Assert.All(levels.Take(5), l => Assert.Equal(DrawingGuideMode.Full, l.GuideMode));
        Assert.All(levels.Skip(5).Take(4), l => Assert.Equal(DrawingGuideMode.Faint, l.GuideMode));
        Assert.Equal(DrawingGuideMode.Memory, levels[^1].GuideMode);
        Assert.True(levels[^1].MemorizeTime >= TimeSpan.FromSeconds(10));
        Assert.All(levels.Take(9), l => Assert.Equal(TimeSpan.Zero, l.MemorizeTime));
        Assert.Contains(levels, l => l.Figure == DrawingFigure.House);
        Assert.Contains(levels, l => l.Figure == DrawingFigure.Tree);
        for (var i = 1; i < levels.Count - 1; i++)
        {
            Assert.True(levels[i].Tolerance <= levels[i - 1].Tolerance);
            Assert.True(levels[i].CompletionThreshold >= levels[i - 1].CompletionThreshold);
        }

        Assert.All(levels, l => Assert.InRange(l.Tolerance, 0.07, 0.1));
    }

    [Fact]
    public void DifficultyJumps_AreTheFaintTemplateAndTheMemoryMode()
    {
        Assert.Equal([6, 10], Enumerable.Range(1, 10).Where(DrawingLevelCatalog.IsDifficultyJump));
    }

    [Theory]
    [MemberData(nameof(AllLevels))]
    public void Rounds_AreDeterministicAndStayInsideTheSheet(int level)
    {
        var first = _engine.CreateRound(level);
        var second = _engine.CreateRound(level);

        Assert.Equal(first.Level, second.Level);
        Assert.Equal(Points(first.Template), Points(second.Template));
        Assert.All(Points(first.Template), p => Assert.True(p.X is > 0.05 and < 0.95 && p.Y is > 0.05 and < 0.95, p.ToString()));
        Assert.Equal(QuizType.Drawing, DrawingRound.QuizType);
    }

    [Fact]
    public void Templates_NameTheRequiredElements()
    {
        Assert.Equal([DrawingPart.Wall, DrawingPart.Roof], DrawingTemplates.For(DrawingFigure.House).Parts.Select(p => p.Part));
        Assert.Equal(
            [DrawingPart.Wall, DrawingPart.Roof, DrawingPart.LeftWindow, DrawingPart.RightWindow, DrawingPart.Door],
            DrawingTemplates.For(DrawingFigure.DetailedHouse).Parts.Select(p => p.Part));
        Assert.Equal(8, DrawingTemplates.For(DrawingFigure.Sun).Parts.Single(p => p.Part == DrawingPart.Rays).Paths.Count);
        Assert.Equal([DrawingPart.Crown, DrawingPart.Trunk, DrawingPart.Branches], DrawingTemplates.For(DrawingFigure.Tree).Parts.Select(p => p.Part));
        var window = DrawingTemplates.For(DrawingFigure.DetailedHouse).Parts.Single(p => p.Part == DrawingPart.LeftWindow).Paths[0];
        Assert.Equal(window[0], window[^1]);
    }

    [Theory]
    [MemberData(nameof(AllLevels))]
    public void AnAccurateTrace_DrawsEveryElementAndScoresFull(int level)
    {
        var round = _engine.CreateRound(level);

        var evaluation = _engine.Evaluate(round, Trace(round.Template));
        var score = DrawingScoring.Calculate(evaluation);

        Assert.All(evaluation.Parts, p => Assert.True(p.IsComplete, p.Part.ToString()));
        Assert.True(evaluation.Precision > 0.99);
        Assert.Equal(100, score.ScoreValue);
        Assert.Equal(1, score.Accuracy);
    }

    [Theory]
    [MemberData(nameof(AllLevels))]
    public void AShakyTrace_IsStillRewarded(int level)
    {
        var round = _engine.CreateRound(level);

        var accurate = _engine.Evaluate(round, Trace(round.Template));
        var shaky = _engine.Evaluate(round, Trace(round.Template, jitter: 0.03, seed: level));
        var score = DrawingScoring.Calculate(shaky);

        Assert.True(score.ScoreValue >= 85, $"score {score.ScoreValue}");
        Assert.True(shaky.CompletedParts >= round.Template.Parts.Count - 1);
        Assert.True(shaky.Tremor > accurate.Tremor);
        Assert.True(shaky.MeanDeviation > accurate.MeanDeviation);
    }

    [Fact]
    public void AnEmptyDrawing_ScoresZero()
    {
        var round = _engine.CreateRound(1);

        var evaluation = _engine.Evaluate(round, []);
        var score = DrawingScoring.Calculate(evaluation);

        Assert.True(evaluation.IsEmpty);
        Assert.Equal(0, evaluation.CompletedParts);
        Assert.Equal((0, 0), (score.ScoreValue, score.Accuracy));
    }

    [Fact]
    public void AnOffTargetDrawing_ScoresLow()
    {
        var round = _engine.CreateRound(2);
        var corner = Circle(0.5, 0.5, 0.08);

        var evaluation = _engine.Evaluate(round, [corner]);
        var score = DrawingScoring.Calculate(evaluation);

        Assert.Equal(0, evaluation.CompletedParts);
        Assert.True(score.ScoreValue < 10, $"score {score.ScoreValue}");
    }

    [Fact]
    public void HalfACircle_ScoresInBetween()
    {
        var round = _engine.CreateRound(1);
        var half = Circle(0.5, 0.5, 0.35).Take(25).ToList();

        var score = DrawingScoring.Calculate(_engine.Evaluate(round, [half]));

        Assert.InRange(score.ScoreValue, 40, 70);
    }

    [Fact]
    public void ScribblingOverTheWholeSheet_IsNotAFullScore()
    {
        var round = _engine.CreateRound(1);
        var scribble = Enumerable.Range(0, 20)
            .SelectMany(row => new[] { new DrawingPoint(0.02, 0.025 + (row * 0.05)), new DrawingPoint(0.98, 0.025 + (row * 0.05)) })
            .ToList();

        var evaluation = _engine.Evaluate(round, [scribble]);
        var score = DrawingScoring.Calculate(evaluation);

        Assert.True(evaluation.Coverage > 0.8);
        Assert.True(evaluation.LengthRatio > 5);
        Assert.True(score.ScoreValue < 40, $"score {score.ScoreValue}");
    }

    [Fact]
    public void ADotInTheMiddleOfAWindow_DoesNotDrawTheWindow()
    {
        var round = _engine.CreateRound(7);
        var trace = Trace(round.Template).ToList();
        var windowIndex = round.Template.Parts.ToList().FindIndex(p => p.Part == DrawingPart.LeftWindow);
        trace[windowIndex] = [new DrawingPoint(0.34, 0.58)];

        var evaluation = _engine.Evaluate(round, trace);

        Assert.False(evaluation.Parts.Single(p => p.Part == DrawingPart.LeftWindow).IsComplete);
        Assert.Equal(4, evaluation.CompletedParts);
    }

    [Fact]
    public void Resample_SpacesPointsEvenly()
    {
        var points = DrawingEvaluator.Resample([new DrawingPoint(0, 0), new DrawingPoint(0.1, 0)], 0.01);

        Assert.Equal(11, points.Count);
        Assert.All(points.Zip(points.Skip(1)), pair => Assert.Equal(0.01, pair.First.DistanceTo(pair.Second), 6));
    }

    [Fact]
    public async Task StrokeHistory_IsStoredForTheAdmin()
    {
        var round = _engine.CreateRound(5);
        var evaluation = _engine.Evaluate(round, Trace(round.Template, jitter: 0.02, seed: 5));

        await _engine.RecordStrokeHistoryAsync(round, evaluation, TimeSpan.FromSeconds(42));

        var record = Assert.Single(await _engine.GetStrokeHistoryAsync(10));
        Assert.Equal(5, record.DifficultyLevel);
        Assert.Equal(DrawingFigure.House, record.Figure);
        Assert.Equal(evaluation.StrokeCount, record.StrokeCount);
        Assert.Equal(2, record.PartCount);
        Assert.Equal(evaluation.Tremor, record.Tremor, 6);
        Assert.Equal(42, record.DurationSeconds);
        Assert.Equal(Now.UtcDateTime, record.RecordedAtUtc);
    }

    [Fact]
    public void QuizCatalog_KnowsMalstundeAsFineMotor()
    {
        Assert.Equal(CognitiveDimension.FineMotor, QuizCatalog.Get(QuizType.Drawing).Dimension);
        Assert.Equal(10, QuizCatalog.Get(QuizType.Drawing).MaxLevel);
        Assert.Equal(QuizType.Drawing, QuizCatalog.All[^1].QuizType);
        Assert.Equal(6, (int)CognitiveDimension.FineMotor);
        Assert.Equal(7, (int)QuizType.Drawing);
        Assert.Equal(QuizType.ReactionTest, QuizCatalog.All[^2].QuizType);
    }

    [Theory]
    [MemberData(nameof(AllLevels))]
    public void Briefing_IsShortAndNamesTheElements(int level)
    {
        var parameters = DrawingLevelCatalog.Get(level);

        var briefing = DrawingBriefing.For(parameters);

        Assert.True(briefing.Length < 320, briefing);
        Assert.All(parameters.Template.Parts.Where(_ => parameters.Template.Parts.Count > 1), p => Assert.Contains(DrawingBriefing.NameOf(p.Part, parameters.Figure), briefing, StringComparison.Ordinal));
        Assert.Equal(DrawingLevelCatalog.IsDifficultyJump(level), briefing.StartsWith(Erinnerfant.Resources.Strings.AppResources.LevelBriefingHarderNotice, StringComparison.Ordinal));
    }

    internal static IReadOnlyList<IReadOnlyList<DrawingPoint>> Trace(DrawingTemplate template, double jitter = 0, int seed = 0)
    {
        var random = new Random(seed);
        // One stroke per line; the jitter is a slow wobble plus a little noise, like a shaky hand.
        return template.Parts
            .SelectMany(part => part.Paths)
            .Select(path => (IReadOnlyList<DrawingPoint>)DrawingEvaluator.Resample(path, 0.008)
                .Select((p, i) => jitter == 0 ? p : new DrawingPoint(
                    p.X + (jitter * Math.Sin((i * 0.45) + seed)) + (0.2 * jitter * ((random.NextDouble() * 2) - 1)),
                    p.Y + (jitter * Math.Cos((i * 0.37) + seed)) + (0.2 * jitter * ((random.NextDouble() * 2) - 1))))
                .ToList())
            .ToList();
    }

    private static List<DrawingPoint> Circle(double x, double y, double r) =>
        Enumerable.Range(0, 49).Select(i => new DrawingPoint(x + (r * Math.Cos(2 * Math.PI * i / 48)), y + (r * Math.Sin(2 * Math.PI * i / 48)))).ToList();

    private static List<DrawingPoint> Points(DrawingTemplate template) => template.Parts.SelectMany(p => p.Paths).SelectMany(p => p).ToList();
}
