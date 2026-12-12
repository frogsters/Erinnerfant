namespace Erinnerfant.Models.Quiz;

/// <summary>A required element of a "Malstunde" figure (issue #48), checked on its own for rough position and completeness.</summary>
public enum DrawingPart
{
    /// <summary>The whole outline of a single-part figure, named like the figure.</summary>
    Outline,

    /// <summary>The wall of a house.</summary>
    Wall,

    /// <summary>The roof on the house.</summary>
    Roof,

    /// <summary>The disc of the sun.</summary>
    SunDisc,

    /// <summary>The rays around the sun.</summary>
    Rays,

    /// <summary>The left window, a closed shape.</summary>
    LeftWindow,

    /// <summary>The right window, a closed shape.</summary>
    RightWindow,

    /// <summary>The door.</summary>
    Door,

    /// <summary>The petals of a flower.</summary>
    Petals,

    /// <summary>The center of a flower.</summary>
    FlowerCenter,

    /// <summary>The stem of a flower.</summary>
    Stem,

    /// <summary>The leaf on the stem.</summary>
    Leaf,

    /// <summary>The crown of a tree.</summary>
    Crown,

    /// <summary>The trunk of a tree.</summary>
    Trunk,

    /// <summary>The branches in the crown.</summary>
    Branches
}
