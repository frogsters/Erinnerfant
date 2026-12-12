using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>One required element of a template: one or more lines, e.g. the eight rays of the sun.</summary>
/// <param name="Part">The element.</param>
/// <param name="Paths">The lines of the element in area coordinates; a closed shape repeats its first point at the end.</param>
public sealed record DrawingTemplatePart(DrawingPart Part, IReadOnlyList<IReadOnlyList<DrawingPoint>> Paths);

/// <summary>The template of a "Malstunde" figure (issue #48): its required elements in drawing order.</summary>
/// <param name="Figure">The figure.</param>
/// <param name="Parts">The required elements.</param>
public sealed record DrawingTemplate(DrawingFigure Figure, IReadOnlyList<DrawingTemplatePart> Parts);
