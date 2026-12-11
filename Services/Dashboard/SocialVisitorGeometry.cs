namespace Erinnerfant.Services.Dashboard;

/// <summary>The area a visitor occupies in one frame, in design units of the visitor canvas.</summary>
public readonly record struct SocialVisitorExtents(float MinX, float MinY, float MaxX, float MaxY);

/// <summary>
/// Geometry of the visitor animals (issue #33) in design units: a canvas with two slots standing on the horizon, the
/// art box of every animal within its slot and how far it may hop, so no frame is ever clipped by the view.
/// </summary>
public static class SocialVisitorGeometry
{
    /// <summary>Width of one slot.</summary>
    public const float SlotWidth = 36;

    /// <summary>Space between the two slots.</summary>
    public const float SlotGap = 4;

    /// <summary>Width of the whole canvas.</summary>
    public const float CanvasWidth = (SlotWidth * SocialVisitorPolicy.MaxVisitors) + SlotGap;

    /// <summary>Height of the whole canvas.</summary>
    public const float CanvasHeight = 40;

    /// <summary>The ground line the animals stand on.</summary>
    public const float GroundY = 38;

    /// <summary>Gets the left edge of a slot; the first visitor stands next to the elephant on the right.</summary>
    public static float SlotLeft(int slot) => slot == 0 ? SlotWidth + SlotGap : 0;

    /// <summary>Gets the art box of an animal at rest, relative to its slot.</summary>
    public static (float MinX, float MinY, float MaxX, float MaxY) ArtBox(SocialVisitorKind kind) => kind switch
    {
        SocialVisitorKind.Bird => (6, 18, 30, GroundY),
        SocialVisitorKind.Hedgehog => (3, 20, 33, GroundY),
        SocialVisitorKind.Meerkat => (10, 7, 26, GroundY),
        _ => (2, 12, 34, GroundY)
    };

    /// <summary>Gets how far an animal lifts off the ground at most.</summary>
    public static float MaxLift(SocialVisitorKind kind) => kind switch
    {
        SocialVisitorKind.Bird => 8,
        SocialVisitorKind.Meerkat => 3,
        _ => 4
    };

    /// <summary>Gets the lift of an animal after <paramref name="seconds"/> of motion; zero or less means resting.</summary>
    /// <param name="kind">The animal.</param>
    /// <param name="seconds">Seconds of motion.</param>
    /// <param name="slot">The slot, so two visitors never move in step.</param>
    public static float Lift(SocialVisitorKind kind, double seconds, int slot)
    {
        if (seconds <= 0)
        {
            return 0;
        }

        // A short hop every 2.4 seconds, the bird a light flutter.
        var period = kind == SocialVisitorKind.Bird ? 1.6 : 2.4;
        var cycle = (seconds + (slot * 0.7)) % period;
        var hop = cycle < 0.5 ? Math.Sin(cycle / 0.5 * Math.PI) : 0;
        return (float)(hop * MaxLift(kind));
    }

    /// <summary>Gets the area of an animal in a slot, lifted by <paramref name="lift"/>.</summary>
    public static SocialVisitorExtents GetExtents(SocialVisitorKind kind, int slot, float lift)
    {
        var (minX, minY, maxX, maxY) = ArtBox(kind);
        var left = SlotLeft(slot);
        return new SocialVisitorExtents(left + minX, minY - lift, left + maxX, maxY - lift);
    }
}
