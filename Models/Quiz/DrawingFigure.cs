namespace Erinnerfant.Models.Quiz;

/// <summary>The figures of "Malstunde" (issue #48); stored as a number, so existing values must never change.</summary>
public enum DrawingFigure
{
    /// <summary>A single circle.</summary>
    Circle = 0,

    /// <summary>A square.</summary>
    Square = 1,

    /// <summary>A triangle.</summary>
    Triangle = 2,

    /// <summary>A heart.</summary>
    Heart = 3,

    /// <summary>A house of a wall and a roof.</summary>
    House = 4,

    /// <summary>A sun with rays.</summary>
    Sun = 5,

    /// <summary>A house with roof, two windows and a door.</summary>
    DetailedHouse = 6,

    /// <summary>A flower with petals, center, stem and leaf.</summary>
    Flower = 7,

    /// <summary>A tree with crown, trunk and branches.</summary>
    Tree = 8
}
