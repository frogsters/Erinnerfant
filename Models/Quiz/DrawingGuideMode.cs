namespace Erinnerfant.Models.Quiz;

/// <summary>How the template of a "Malstunde" level (issue #48) is shown while drawing.</summary>
public enum DrawingGuideMode
{
    /// <summary>A clear, dashed light outline to trace.</summary>
    Full,

    /// <summary>A faint, thin outline that needs a closer look.</summary>
    Faint,

    /// <summary>The template is shown only before drawing and then drawn from memory.</summary>
    Memory
}
