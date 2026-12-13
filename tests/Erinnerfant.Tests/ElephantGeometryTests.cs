using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Tests;

public class ElephantGeometryTests
{
    /// <summary>Design units that must stay free between the elephant and the canvas edge at any moment.</summary>
    private const float Clearance = 1;

    public static TheoryData<TamagotchiMood> Moods => new() { TamagotchiMood.Happy, TamagotchiMood.Overjoyed, TamagotchiMood.Sad, TamagotchiMood.Angry };

    [Theory]
    [MemberData(nameof(Moods))]
    public void EveryFrameOfEveryMood_StaysInsideTheCanvasWithClearance(TamagotchiMood mood)
    {
        var worst = Sample(mood).Aggregate((a, b) => a.Union(b));

        Assert.True(worst.MinX >= -ElephantGeometry.MarginLeft + Clearance, $"left edge {worst.MinX}");
        Assert.True(worst.MinY >= -ElephantGeometry.MarginTop + Clearance, $"top edge {worst.MinY}");
        Assert.True(worst.MaxX <= ElephantGeometry.ArtWidth + ElephantGeometry.MarginRight - Clearance, $"right edge {worst.MaxX}");
        Assert.True(worst.MaxY <= ElephantGeometry.ArtHeight - Clearance, $"bottom edge {worst.MaxY}");
    }

    [Fact]
    public void TheTrotIn_StaysInsideTheCanvas()
    {
        for (var seconds = 0.0; seconds < 1; seconds += 0.01)
        {
            var extents = ElephantGeometry.GetExtents(TamagotchiMood.Happy, ElephantMotion.For(TamagotchiMood.Happy, seconds, isEntering: true));

            Assert.True(extents.MinY >= -ElephantGeometry.MarginTop + Clearance);
        }
    }

    [Fact]
    public void TheMarginsAreNeeded_TheHeartAndTheTrunkLeaveTheArtBox()
    {
        var happy = Sample(TamagotchiMood.Happy).Aggregate((a, b) => a.Union(b));

        Assert.True(happy.MinY < 0, "the heart floats above the art box");
        Assert.True(happy.MinX < 0, "the trunk swings left of the art box");
    }

    [Fact]
    public void TheCanvas_IsTheArtBoxPlusTheMargins()
    {
        Assert.Equal(ElephantGeometry.MarginLeft + ElephantGeometry.ArtWidth + ElephantGeometry.MarginRight, ElephantGeometry.CanvasWidth);
        Assert.Equal(ElephantGeometry.MarginTop + ElephantGeometry.ArtHeight, ElephantGeometry.CanvasHeight);
    }

    [Fact]
    public void AnElephantAtRest_StandsInsideTheArtBox()
    {
        var rest = ElephantGeometry.GetExtents(TamagotchiMood.Sad, ElephantMotion.Still);

        Assert.True(rest.MaxY <= ElephantGeometry.ArtHeight);
        Assert.True(rest.MaxX <= ElephantGeometry.ArtWidth);
    }

    private static IEnumerable<ElephantExtents> Sample(TamagotchiMood mood)
    {
        for (var seconds = 0.0; seconds < 24; seconds += 0.005)
        {
            yield return ElephantGeometry.GetExtents(mood, ElephantMotion.For(mood, seconds, isEntering: false));
        }
    }
}
