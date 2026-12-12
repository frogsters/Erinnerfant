using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

/// <summary>
/// Covers the difficulty-jump notice in the level briefings of the picture puzzle, "Finde Hugo" and "Durchgerüttelt"
/// (issues #26, #36).
/// </summary>
public class LevelBriefingTests
{
    private const string Notice = "Jetzt wird es schwieriger:";

    [Fact]
    public void Notice_IsTheFriendlyGermanHintEndingWithAColon()
    {
        Assert.Equal(Notice, AppResources.LevelBriefingHarderNotice);
    }

    [Fact]
    public void PicturePuzzle_AnnouncesHelperGridRotationTimeLimitAndLargerGrids()
    {
        AssertJumps(ImagePuzzleLevelCatalog.Levels.Select(l => l.Level), ImagePuzzleLevelCatalog.IsDifficultyJump, [3, 5, 7, 8, 11]);

        foreach (var level in ImagePuzzleLevelCatalog.Levels)
        {
            AssertNotice(ImagePuzzleBriefing.For(level), ImagePuzzleLevelCatalog.IsDifficultyJump(level.Level));
        }
    }

    [Fact]
    public void FindHugo_AnnouncesLargerSquareBoardsAndSelfTurningCards()
    {
        AssertJumps(FindHugoLevelCatalog.Levels.Select(l => l.Level), FindHugoLevelCatalog.IsDifficultyJump, [4, 5, 6, 10, 17]);

        foreach (var level in FindHugoLevelCatalog.Levels)
        {
            AssertNotice(FindHugoBriefing.For(level, "Hugo"), FindHugoLevelCatalog.IsDifficultyJump(level.Level));
        }
    }

    [Fact]
    public void Durchgeruettelt_AnnouncesMoreItemsAndMoreIntermediateQuestions()
    {
        AssertJumps(DiceQuizLevelCatalog.Levels.Select(l => l.Level), DiceQuizLevelCatalog.IsDifficultyJump, [3, 5, 9, 10, 15, 19]);

        foreach (var level in DiceQuizLevelCatalog.Levels)
        {
            var briefing = DiceQuizBriefing.For(level, DiceQuizLevelCatalog.ModeFor(level.Level));
            AssertNotice(briefing, DiceQuizLevelCatalog.IsDifficultyJump(level.Level));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void DifficultyJump_RejectsLevelsThatDoNotExist(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FindHugoLevelCatalog.IsDifficultyJump(level));
        Assert.Throws<ArgumentOutOfRangeException>(() => DiceQuizLevelCatalog.IsDifficultyJump(level));
    }

    [Fact]
    public void PicturePuzzleDifficultyJump_RejectsLevelsThatDoNotExist()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ImagePuzzleLevelCatalog.IsDifficultyJump(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ImagePuzzleLevelCatalog.IsDifficultyJump(ImagePuzzleLevelCatalog.MaxLevel + 1));
    }

    private static void AssertJumps(IEnumerable<int> levels, Func<int, bool> isJump, int[] expected)
    {
        var all = levels.ToList();
        Assert.False(isJump(1));
        Assert.Equal(expected, all.Where(isJump));
        Assert.InRange(expected.Length, 3, 6);
    }

    private static void AssertNotice(string briefing, bool isJump)
    {
        Assert.Equal(isJump, briefing.StartsWith(Notice + " ", StringComparison.Ordinal));
        Assert.Equal(isJump ? 1 : 0, CountOf(briefing, Notice));
        var sentences = briefing.Split(['.', '!'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.InRange(sentences.Length, 2, 4);
    }

    private static int CountOf(string text, string part) => text.Split(part).Length - 1;
}
