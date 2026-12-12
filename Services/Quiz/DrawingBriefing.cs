using System.Globalization;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The short level briefing of "Malstunde" (issues #26, #48), shown in large type and read aloud at every level start,
/// plus the German names of the figures and their elements.
/// </summary>
public static class DrawingBriefing
{
    /// <summary>Gets the briefing of a level.</summary>
    /// <param name="level">The level.</param>
    public static string For(DrawingLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var culture = CultureInfo.CurrentCulture;
        var sentences = new List<string>
        {
            level.GuideMode switch
            {
                DrawingGuideMode.Faint => AppResources.DrawingBriefingGuideFaint,
                DrawingGuideMode.Memory => string.Format(culture, AppResources.DrawingBriefingMemoryFormat, (int)level.MemorizeTime.TotalSeconds),
                _ => AppResources.DrawingBriefingGuideFull
            }
        };
        var parts = level.Template.Parts;
        if (parts.Count > 1)
        {
            sentences.Add(string.Format(culture, AppResources.DrawingBriefingPartsFormat, PartList(parts.Select(p => p.Part), level.Figure)));
        }

        sentences.Add(AppResources.DrawingBriefingFinish);
        return LevelBriefing.WithDifficultyNotice(string.Join(' ', sentences), DrawingLevelCatalog.IsDifficultyJump(level.Level));
    }

    /// <summary>Gets the German name of a figure, e.g. "Haus".</summary>
    /// <param name="figure">The figure.</param>
    public static string NameOf(DrawingFigure figure) => figure switch
    {
        DrawingFigure.Circle => AppResources.DrawingFigureCircle,
        DrawingFigure.Square => AppResources.DrawingFigureSquare,
        DrawingFigure.Triangle => AppResources.DrawingFigureTriangle,
        DrawingFigure.Heart => AppResources.DrawingFigureHeart,
        DrawingFigure.House => AppResources.DrawingFigureHouse,
        DrawingFigure.Sun => AppResources.DrawingFigureSun,
        DrawingFigure.DetailedHouse => AppResources.DrawingFigureDetailedHouse,
        DrawingFigure.Flower => AppResources.DrawingFigureFlower,
        DrawingFigure.Tree => AppResources.DrawingFigureTree,
        _ => throw new ArgumentOutOfRangeException(nameof(figure), figure, "Unknown figure.")
    };

    /// <summary>Gets the German name of an element; the outline of a single-part figure is named like the figure.</summary>
    /// <param name="part">The element.</param>
    /// <param name="figure">The figure it belongs to.</param>
    public static string NameOf(DrawingPart part, DrawingFigure figure) => part switch
    {
        DrawingPart.Outline => NameOf(figure),
        DrawingPart.Wall => AppResources.DrawingPartWall,
        DrawingPart.Roof => AppResources.DrawingPartRoof,
        DrawingPart.SunDisc => AppResources.DrawingPartSunDisc,
        DrawingPart.Rays => AppResources.DrawingPartRays,
        DrawingPart.LeftWindow => AppResources.DrawingPartLeftWindow,
        DrawingPart.RightWindow => AppResources.DrawingPartRightWindow,
        DrawingPart.Door => AppResources.DrawingPartDoor,
        DrawingPart.Petals => AppResources.DrawingPartPetals,
        DrawingPart.FlowerCenter => AppResources.DrawingPartFlowerCenter,
        DrawingPart.Stem => AppResources.DrawingPartStem,
        DrawingPart.Leaf => AppResources.DrawingPartLeaf,
        DrawingPart.Crown => AppResources.DrawingPartCrown,
        DrawingPart.Trunk => AppResources.DrawingPartTrunk,
        DrawingPart.Branches => AppResources.DrawingPartBranches,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "Unknown part.")
    };

    /// <summary>Joins element names into a readable list, e.g. "Hauswand, Dach".</summary>
    /// <param name="parts">The elements.</param>
    /// <param name="figure">The figure they belong to.</param>
    public static string PartList(IEnumerable<DrawingPart> parts, DrawingFigure figure) =>
        string.Join(", ", parts.Select(p => NameOf(p, figure)));
}
