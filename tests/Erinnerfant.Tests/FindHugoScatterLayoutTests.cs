using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

/// <summary>Covers the scattered coaster placement of "Finde Hugo" from level 5 (issue #28).</summary>
public class FindHugoScatterLayoutTests
{
    public static TheoryData<int, double, double> ScatteredLevelsAndViewports()
    {
        var data = new TheoryData<int, double, double>();
        foreach (var level in FindHugoLevelCatalog.Levels.Where(l => l.IsScattered))
        {
            foreach (var (width, height) in new[] { (360d, 500d), (384d, 600d), (412d, 650d) })
            {
                data.Add(level.Level, width, height);
            }
        }

        return data;
    }

    [Fact]
    public void Scattering_StartsAtLevelFive()
    {
        Assert.Equal(5, FindHugoLevelCatalog.FirstScatteredLevel);
        Assert.All(FindHugoLevelCatalog.Levels.Where(l => l.Level < 5), l => Assert.Equal(FindHugoBoardLayoutMode.Grid, l.LayoutMode));
        Assert.All(FindHugoLevelCatalog.Levels.Where(l => l.Level >= 5), l => Assert.Equal(FindHugoBoardLayoutMode.Scattered, l.LayoutMode));
        Assert.Equal(25, FindHugoLevelCatalog.MaxLevel is var max ? FindHugoLevelCatalog.Get(max).CardCount : 0);
    }

    [Theory]
    [MemberData(nameof(ScatteredLevelsAndViewports))]
    public void Place_KeepsEveryCoasterInsideTheTableWithoutOverlap(int levelNumber, double width, double height)
    {
        var level = FindHugoLevelCatalog.Get(levelNumber);
        for (var seed = 1; seed <= 12; seed++)
        {
            var coasters = FindHugoScatterLayout.Place(width, height, level.CardCount, level.Columns, level.Rows, seed * 7919);

            Assert.Equal(level.CardCount, coasters.Count);
            Assert.All(coasters, c =>
            {
                Assert.True(c.Diameter >= 40, $"coaster of {c.Diameter} is too small to tap");
                Assert.True(c.X >= FindHugoScatterLayout.Padding - 0.001, $"left {c.X}");
                Assert.True(c.Y >= FindHugoScatterLayout.Padding - 0.001, $"top {c.Y}");
                Assert.True(c.X + c.Diameter <= width - FindHugoScatterLayout.Padding + 0.001, $"right {c.X + c.Diameter}");
                Assert.True(c.Y + c.Diameter <= height - FindHugoScatterLayout.Padding + 0.001, $"bottom {c.Y + c.Diameter}");
            });

            for (var i = 0; i < coasters.Count; i++)
            {
                for (var j = i + 1; j < coasters.Count; j++)
                {
                    var dx = coasters[i].CenterX - coasters[j].CenterX;
                    var dy = coasters[i].CenterY - coasters[j].CenterY;
                    var distance = Math.Sqrt((dx * dx) + (dy * dy));
                    Assert.True(distance >= coasters[i].Diameter + FindHugoScatterLayout.MinGap - 0.001, $"level {levelNumber}: {distance} < {coasters[i].Diameter + FindHugoScatterLayout.MinGap}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(ScatteredLevelsAndViewports))]
    public void Place_IsDeterministicForTheSameSeed(int levelNumber, double width, double height)
    {
        var level = FindHugoLevelCatalog.Get(levelNumber);
        var first = FindHugoScatterLayout.Place(width, height, level.CardCount, level.Columns, level.Rows, 4711);
        var second = FindHugoScatterLayout.Place(width, height, level.CardCount, level.Columns, level.Rows, 4711);
        var other = FindHugoScatterLayout.Place(width, height, level.CardCount, level.Columns, level.Rows, 4712);

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
    }

    [Fact]
    public void Place_FallsBackToAJitteredGridOnAVeryDenseTable()
    {
        // A tiny table forces dart throwing to give up, so the guaranteed fallback has to keep the rules.
        var coasters = FindHugoScatterLayout.Place(120, 140, 25, 5, 5, 99);

        Assert.Equal(25, coasters.Count);
        for (var i = 0; i < coasters.Count; i++)
        {
            Assert.True(coasters[i].X >= -0.001 && coasters[i].Y >= -0.001);
            Assert.True(coasters[i].X + coasters[i].Diameter <= 120.001);
            Assert.True(coasters[i].Y + coasters[i].Diameter <= 140.001);
            for (var j = i + 1; j < coasters.Count; j++)
            {
                var dx = coasters[i].CenterX - coasters[j].CenterX;
                var dy = coasters[i].CenterY - coasters[j].CenterY;
                Assert.True(Math.Sqrt((dx * dx) + (dy * dy)) >= coasters[i].Diameter - 0.001);
            }
        }
    }

    [Fact]
    public void Place_ReturnsNothingWithoutCoastersOrSpace()
    {
        Assert.Empty(FindHugoScatterLayout.Place(300, 400, 0, 3, 3, 1));
        Assert.Empty(FindHugoScatterLayout.Place(0, 400, 9, 3, 3, 1));
        Assert.Empty(FindHugoScatterLayout.Place(double.PositiveInfinity, 400, 9, 3, 3, 1));
    }
}
