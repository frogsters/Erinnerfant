using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

/// <summary>Covers the frozen coaster placement of a "Finde Hugo" round (issue #58).</summary>
public class FindHugoScatterPlanTests
{
    private const double Width = 360;
    private const double Height = 560;

    public static TheoryData<int> DenseLevels()
    {
        var data = new TheoryData<int>();
        foreach (var level in FindHugoLevelCatalog.Levels.Where(l => l.Level >= 10))
        {
            data.Add(level.Level);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(DenseLevels))]
    public void Resolve_KeepsEveryPlaceWhileCoastersAreTurnedAndTheHeightJitters(int levelNumber)
    {
        var level = FindHugoLevelCatalog.Get(levelNumber);
        Assert.InRange(level.CardCount, 16, 25);
        var plan = new FindHugoScatterPlan();
        var first = plan.Resolve(Width, Height, level.CardCount, level.Columns, level.Rows, 4711);

        // Every revealed coaster changes the prompt and the frames, so the table is measured again with slightly other heights.
        foreach (var jitter in new[] { 0d, -1d, 2.5, -6d, 11d, -18d, 0d })
        {
            var again = plan.Resolve(Width, Height + jitter, level.CardCount, level.Columns, level.Rows, 4711);

            Assert.Equal(first.Count, again.Count);
            var factor = again[0].Diameter / first[0].Diameter;
            for (var i = 0; i < first.Count; i++)
            {
                Assert.Equal(first[i].X * factor, again[i].X, 6);
                Assert.Equal(first[i].Y * factor, again[i].Y, 6);
            }
        }
    }

    [Fact]
    public void Resolve_ReturnsTheSameInstanceForTheSameSize()
    {
        var level = FindHugoLevelCatalog.Get(FindHugoLevelCatalog.MaxLevel);
        var plan = new FindHugoScatterPlan();
        var first = plan.Resolve(Width, Height, level.CardCount, level.Columns, level.Rows, 7);

        Assert.Same(first, plan.Resolve(Width, Height + 0.2, level.CardCount, level.Columns, level.Rows, 7));
    }

    [Fact]
    public void Resolve_ScaledPlacementStaysInsideTheSmallerTable()
    {
        var level = FindHugoLevelCatalog.Get(FindHugoLevelCatalog.MaxLevel);
        var plan = new FindHugoScatterPlan();
        plan.Resolve(Width, Height, level.CardCount, level.Columns, level.Rows, 7);

        var smaller = plan.Resolve(Width - 10, Height - 40, level.CardCount, level.Columns, level.Rows, 7);

        Assert.All(smaller, c =>
        {
            Assert.True(c.X >= 0 && c.Y >= 0);
            Assert.True(c.X + c.Diameter <= Width - 10 + 0.001);
            Assert.True(c.Y + c.Diameter <= Height - 40 + 0.001);
        });
    }

    [Fact]
    public void Resolve_PlacesAnewWhenTheTableChangesGenuinely()
    {
        var level = FindHugoLevelCatalog.Get(FindHugoLevelCatalog.MaxLevel);
        var plan = new FindHugoScatterPlan();
        plan.Resolve(Width, Height, level.CardCount, level.Columns, level.Rows, 7);

        var rotated = plan.Resolve(Height, Width, level.CardCount, level.Columns, level.Rows, 7);

        Assert.Equal(FindHugoScatterLayout.Place(Height, Width, level.CardCount, level.Columns, level.Rows, 7), rotated);
    }

    [Fact]
    public void Resolve_PlacesAnewForANewSeedAndAfterReset()
    {
        var level = FindHugoLevelCatalog.Get(FindHugoLevelCatalog.MaxLevel);
        var plan = new FindHugoScatterPlan();
        var first = plan.Resolve(Width, Height, level.CardCount, level.Columns, level.Rows, 7);

        var nextRound = plan.Resolve(Width, Height, level.CardCount, level.Columns, level.Rows, 8);
        Assert.Equal(FindHugoScatterLayout.Place(Width, Height, level.CardCount, level.Columns, level.Rows, 8), nextRound);
        Assert.NotEqual(first, nextRound);

        plan.Reset();
        Assert.False(plan.HasPlacement);
        Assert.Null(plan.Current());
        Assert.Equal(first, plan.Resolve(Width, Height, level.CardCount, level.Columns, level.Rows, 7));
    }

    [Fact]
    public void Current_ReusesThePlacementWithoutPlacingAnything()
    {
        var level = FindHugoLevelCatalog.Get(FindHugoLevelCatalog.MaxLevel);
        var plan = new FindHugoScatterPlan();
        Assert.Null(plan.Current());

        var first = plan.Resolve(Width, Height, level.CardCount, level.Columns, level.Rows, 7);

        Assert.Same(first, plan.Current());
    }

    [Fact]
    public void Resolve_PlacesNothingWithoutCoasters()
    {
        var plan = new FindHugoScatterPlan();

        Assert.Empty(plan.Resolve(Width, Height, 0, 3, 3, 1));
        Assert.False(plan.HasPlacement);
    }
}
