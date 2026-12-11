using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

public class ImagePuzzleLevelTests
{
    [Fact]
    public void Catalog_HasTenStandardLevelsAndAnExtensionInAscendingOrder()
    {
        Assert.Equal(10, ImagePuzzleLevelCatalog.StandardLevelCount);
        Assert.Equal(Enumerable.Range(1, ImagePuzzleLevelCatalog.MaxLevel), ImagePuzzleLevelCatalog.Levels.Select(l => l.Level));
        Assert.True(ImagePuzzleLevelCatalog.MaxLevel > 10);
        Assert.All(ImagePuzzleLevelCatalog.Levels, l => Assert.Equal(l.Level > 10, l.IsExtension));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Levels1To2_Are3x3WithTheHelperGrid(int level)
    {
        var parameters = ImagePuzzleLevelCatalog.Get(level);

        Assert.Equal(3, parameters.GridSize);
        Assert.True(parameters.ShowsHelperGrid);
        Assert.False(parameters.RotatesPieces);
        Assert.False(parameters.HasTimeLimit);
    }

    [Fact]
    public void FromLevel3_TheHelperGridIsGone()
    {
        Assert.All(ImagePuzzleLevelCatalog.Levels.Where(l => l.Level >= 3), l => Assert.False(l.ShowsHelperGrid));
    }

    [Fact]
    public void FromLevel5_PiecesAreRotated()
    {
        Assert.All(ImagePuzzleLevelCatalog.Levels, l => Assert.Equal(l.Level >= 5, l.RotatesPieces));
    }

    [Fact]
    public void FromLevel7_ThereIsATimeLimit()
    {
        Assert.All(ImagePuzzleLevelCatalog.Levels, l => Assert.Equal(l.Level >= 7, l.HasTimeLimit));
    }

    [Fact]
    public void Levels8To10_Are4x4AndLevelsBelowAre3x3()
    {
        Assert.All(ImagePuzzleLevelCatalog.Levels.Where(l => l.Level <= 7), l => Assert.Equal(3, l.GridSize));
        Assert.All(ImagePuzzleLevelCatalog.Levels.Where(l => l.Level is >= 8 and <= 10), l => Assert.Equal(4, l.GridSize));
        Assert.All(ImagePuzzleLevelCatalog.Levels.Where(l => l.IsExtension), l => Assert.True(l.GridSize >= 4));
    }

    [Fact]
    public void Catalog_IsDeterministic()
    {
        // The table is frozen: changing a level breaks the comparability of old scores (issue #26).
        var signature = string.Join(";", ImagePuzzleLevelCatalog.Levels.Select(l =>
            $"{l.Level}:{l.GridSize}:{l.ShowsHelperGrid}:{l.RotatesPieces}:{l.TimeLimit?.TotalSeconds}:{l.ReferenceTime.TotalSeconds}"));

        Assert.Equal(
            "1:3:True:False::90;2:3:True:False::75;3:3:False:False::90;4:3:False:False::75;5:3:False:True::120;"
            + "6:3:False:True::100;7:3:False:True:180:100;8:4:False:True:300:200;9:4:False:True:240:170;"
            + "10:4:False:True:200:150;11:5:False:True:420:300;12:5:False:True:360:260",
            signature);
        Assert.Same(ImagePuzzleLevelCatalog.Get(4), ImagePuzzleLevelCatalog.Get(4));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Get_RejectsUnknownLevels(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ImagePuzzleLevelCatalog.Get(level));
    }

    [Theory]
    [InlineData(-3, false, 1)]
    [InlineData(5, false, 5)]
    [InlineData(11, false, 10)]
    [InlineData(11, true, 11)]
    [InlineData(40, true, 12)]
    public void Clamp_LimitsToTheSelectableLevels(int level, bool unlocked, int expected)
    {
        Assert.Equal(expected, ImagePuzzleLevelCatalog.Clamp(level, unlocked));
    }

    [Fact]
    public void Score_OfAPerfectFastRoundIs100()
    {
        var level = ImagePuzzleLevelCatalog.Get(1);

        var score = SpatialOrientationScoring.Calculate(level, 9, moves: 6, minimumMoves: 6, TimeSpan.FromSeconds(30));

        Assert.Equal(100, score.ScoreValue);
        Assert.Equal(1, score.Accuracy);
    }

    [Fact]
    public void Score_DropsWithExtraMovesAndSlowRounds()
    {
        var level = ImagePuzzleLevelCatalog.Get(1);

        var extraMoves = SpatialOrientationScoring.Calculate(level, 9, moves: 12, minimumMoves: 6, TimeSpan.FromSeconds(30));
        var slow = SpatialOrientationScoring.Calculate(level, 9, moves: 6, minimumMoves: 6, TimeSpan.FromSeconds(180));

        Assert.Equal(85, extraMoves.ScoreValue);
        Assert.Equal(90, slow.ScoreValue);
    }

    [Fact]
    public void Score_OfAnUnfinishedBoardScalesWithTheCorrectPieces()
    {
        var level = ImagePuzzleLevelCatalog.Get(8);

        var none = SpatialOrientationScoring.Calculate(level, 0, moves: 3, minimumMoves: 20, TimeSpan.FromMinutes(5));
        var half = SpatialOrientationScoring.Calculate(level, 8, moves: 20, minimumMoves: 20, TimeSpan.FromSeconds(100));

        Assert.Equal(0, none.ScoreValue);
        Assert.Equal(50, half.ScoreValue);
        Assert.Equal(0.5, half.Accuracy);
    }

    [Fact]
    public void Score_RejectsImpossibleValues()
    {
        var level = ImagePuzzleLevelCatalog.Get(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialOrientationScoring.Calculate(level, 10, 1, 1, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialOrientationScoring.Calculate(level, -1, 1, 1, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialOrientationScoring.Calculate(level, 1, -1, 1, TimeSpan.Zero));
    }
}
