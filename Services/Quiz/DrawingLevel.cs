using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed parameters of one "Malstunde" level (issue #48). A level number always stands for exactly these parameters,
/// so scores stay comparable over weeks (issue #26).
/// </summary>
/// <param name="Level">The level number, from 1 to <see cref="DrawingLevelCatalog.MaxLevel"/>.</param>
/// <param name="Figure">The figure to draw.</param>
/// <param name="GuideMode">How the template is shown while drawing.</param>
/// <param name="Tolerance">How far a stroke may stay from the template and still count, relative to the side of the area.</param>
/// <param name="CompletionThreshold">The share of an element that must be traced for the element to count as drawn.</param>
/// <param name="MemorizeTime">How long the template is shown before drawing from memory; zero without memory mode.</param>
public sealed record DrawingLevel(
    int Level,
    DrawingFigure Figure,
    DrawingGuideMode GuideMode,
    double Tolerance,
    double CompletionThreshold,
    TimeSpan MemorizeTime)
{
    /// <summary>Gets the template of the figure.</summary>
    public DrawingTemplate Template => DrawingTemplates.For(Figure);

    /// <summary>Gets a value indicating whether the figure is drawn from memory.</summary>
    public bool IsFromMemory => GuideMode == DrawingGuideMode.Memory;
}
