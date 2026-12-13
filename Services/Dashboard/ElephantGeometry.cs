using System.Numerics;
using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Services.Dashboard;

/// <summary>The offsets of one animation frame of the elephant, in design units; all zero at rest.</summary>
/// <param name="ShiftX">Sideways shift of the whole elephant.</param>
/// <param name="Lift">Vertical shift; negative lifts the elephant.</param>
/// <param name="TiltDegrees">Rotation around the feet, clockwise.</param>
/// <param name="FrontLegLift">How far the front leg is raised.</param>
/// <param name="TrunkSwing">Sideways swing of the trunk tip.</param>
/// <param name="AccentPhase">Progress of the floating accent (heart, sleep marks, steam) from 0 to 1.</param>
public readonly record struct ElephantMotion(float ShiftX, float Lift, float TiltDegrees, float FrontLegLift, float TrunkSwing, float AccentPhase)
{
    private static readonly ElephantMotion Rest = new(0, 0, 0, 0, 0, 0.5f);

    /// <summary>Gets the frame of an elephant that stands still.</summary>
    public static ElephantMotion Still => Rest;

    /// <summary>Gets the frame of <paramref name="mood"/> after <paramref name="seconds"/> of motion.</summary>
    /// <param name="mood">The mood that decides the movement.</param>
    /// <param name="seconds">Seconds of motion; zero or less means resting.</param>
    /// <param name="isEntering">Whether the elephant is trotting in.</param>
    public static ElephantMotion For(TamagotchiMood mood, double seconds, bool isEntering)
    {
        var sparkles = mood == TamagotchiMood.Overjoyed;
        mood = mood.PoseOf();
        if (isEntering)
        {
            // A light trot while arriving.
            var step = (float)Math.Abs(Math.Sin(seconds * Math.PI * 5));
            return Rest with { Lift = -step * 3, FrontLegLift = step * 4 };
        }

        if (seconds <= 0)
        {
            return Rest;
        }

        switch (mood)
        {
            case TamagotchiMood.Happy:
                {
                    // Gentle dance: a small bounce with a sway, about one step per 1.2 seconds.
                    var beat = Math.Sin(seconds * Math.PI / 0.6);
                    return new ElephantMotion(0, -(float)Math.Abs(beat) * 4, (float)beat * 4, (float)Math.Max(0, beat) * 3, (float)beat * 2, (float)((Math.Sin(seconds * 2) + 1) / 2));
                }

            case TamagotchiMood.Sad:
                {
                    // Slow sigh and sway over four seconds.
                    var breath = Math.Sin(seconds * Math.PI / 2);
                    return new ElephantMotion(0, (float)breath * 1.2f, (float)breath * 1.5f, 0, (float)breath * 1.5f, (float)((seconds % 4) / 4));
                }

            default:
                {
                    // A short comic stomp at the start of every three seconds, then rest.
                    var cycle = seconds % 3;
                    if (cycle > 0.8)
                    {
                        return Rest with { AccentPhase = (float)((cycle - 0.8) / 2.2) };
                    }

                    var stomp = (float)Math.Abs(Math.Sin(cycle * Math.PI / 0.4));
                    return new ElephantMotion((float)Math.Sin(cycle * 30) * 0.8f, 0, 0, stomp * 6, 0, 0);
                }
        }
    }
}

/// <summary>One cubic curve of the elephant's trunk.</summary>
/// <param name="Control1">First control point.</param>
/// <param name="Control2">Second control point.</param>
/// <param name="End">End point.</param>
public readonly record struct ElephantTrunkCurve(Vector2 Control1, Vector2 Control2, Vector2 End);

/// <summary>A puff of steam of the grumpy elephant.</summary>
/// <param name="Center">Center of the puff.</param>
/// <param name="Radius">Radius of the puff.</param>
public readonly record struct ElephantSteamPuff(Vector2 Center, float Radius);

/// <summary>A sleep mark ("z") of the sad elephant.</summary>
/// <param name="Position">Left and baseline of the letter.</param>
/// <param name="FontSize">Font size of the letter.</param>
public readonly record struct ElephantSleepMark(Vector2 Position, float FontSize);

/// <summary>The area an elephant frame occupies, in design units.</summary>
public readonly record struct ElephantExtents(float MinX, float MinY, float MaxX, float MaxY)
{
    /// <summary>Gets the smallest extents covering this and <paramref name="other"/>.</summary>
    public ElephantExtents Union(ElephantExtents other) =>
        new(Math.Min(MinX, other.MinX), Math.Min(MinY, other.MinY), Math.Max(MaxX, other.MaxX), Math.Max(MaxY, other.MaxY));
}

/// <summary>
/// Geometry of the elephant mascot (issue #31) in design units: the art box of the elephant at rest, the safe margins
/// around it for everything that moves outside that box (the lifted trunk, the floating heart, sleep marks and steam)
/// and a conservative calculation of the area a frame occupies, so no animation can ever be clipped by the view.
/// </summary>
public static class ElephantGeometry
{
    /// <summary>Width of the art box of the elephant at rest.</summary>
    public const float ArtWidth = 100;

    /// <summary>Height of the art box of the elephant at rest.</summary>
    public const float ArtHeight = 90;

    /// <summary>Free space left of the art box for the swinging trunk.</summary>
    public const float MarginLeft = 12;

    /// <summary>Free space above the art box for the bouncing elephant and everything floating above it.</summary>
    public const float MarginTop = 16;

    /// <summary>Free space right of the art box for the tail.</summary>
    public const float MarginRight = 4;

    /// <summary>The sparkles of the overjoyed elephant (issue #91): center and radius in art units.</summary>
    public static IReadOnlyList<(float X, float Y, float Size)> Sparkles { get; } = [(66, 8, 3.2f), (80, 16, 2.4f), (58, 20, 2f)];

    /// <summary>Width of the whole canvas including the safe margins.</summary>
    public const float CanvasWidth = MarginLeft + ArtWidth + MarginRight;

    /// <summary>Height of the whole canvas including the safe margins.</summary>
    public const float CanvasHeight = MarginTop + ArtHeight;

    /// <summary>Center of the rotation of the tilt, between the feet.</summary>
    public static readonly Vector2 Pivot = new(60, 84);

    /// <summary>Gets the start of the trunk, at the face.</summary>
    public static Vector2 TrunkStart { get; } = new(20, 44);

    /// <summary>Gets the stroke width of the trunk outline.</summary>
    public static float TrunkOutlineSize => 9.5f;

    /// <summary>Gets the position of the heart of the happy elephant.</summary>
    public static Vector2 HeartCenter(float phase) => new(12, 8 - (phase * 3));

    /// <summary>Gets the size of the heart of the happy elephant.</summary>
    public static float HeartSize => 5;

    /// <summary>Gets the sleep marks of the sad elephant.</summary>
    public static IReadOnlyList<ElephantSleepMark> SleepMarks(float phase) =>
        [new(new Vector2(48, 6 - (phase * 2)), 11), new(new Vector2(56, 1 - (phase * 2)), 8)];

    /// <summary>Gets the steam puffs of the grumpy elephant.</summary>
    public static IReadOnlyList<ElephantSteamPuff> SteamPuffs(float phase) =>
        [new(new Vector2(50, 16 - (phase * 2)), 4), new(new Vector2(56, 13 - (phase * 3)), 3), new(new Vector2(61, 9 - (phase * 4)), 2.2f)];

    /// <summary>Gets the curves of the trunk, which starts at <see cref="TrunkStart"/>.</summary>
    public static IReadOnlyList<ElephantTrunkCurve> TrunkCurves(TamagotchiMood mood, float swing) => mood.PoseOf() switch
    {
        // Lifted, curling trunk.
        TamagotchiMood.Happy =>
        [
            new(new Vector2(8, 44), new Vector2(4 + swing, 34), new Vector2(6 + swing, 24)),
            new(new Vector2(7 + swing, 18), new Vector2(14 + swing, 18), new Vector2(13 + swing, 24))
        ],
        TamagotchiMood.Sad => [new(new Vector2(12, 50), new Vector2(10 + swing, 62), new Vector2(14 + swing, 74))],
        _ => [new(new Vector2(10, 48), new Vector2(5 + swing, 52), new Vector2(4 + swing, 60))]
    };

    /// <summary>
    /// Gets a conservative area (never smaller than what is drawn) covering the elephant of <paramref name="mood"/> in
    /// <paramref name="motion"/>, with its origin at the top left of the art box.
    /// </summary>
    public static ElephantExtents GetExtents(TamagotchiMood mood, ElephantMotion motion)
    {
        var sparkles = mood == TamagotchiMood.Overjoyed;
        mood = mood.PoseOf();


        var shapes = new List<Area>();
        if (sparkles)
        {
            foreach (var (x, y, size) in Sparkles)
            {
                shapes.Add(Box(x - size, y - size, x + size, y + size));
            }
        }


        // Tail, legs, body and head with half of their outline.
        shapes.Add(Box(88.2f, 49.2f, 97.3f, 62.8f));
        foreach (var x in new[] { 72f, 82f, 40f, 54f })
        {
            var lift = x == 40 ? motion.FrontLegLift : 0;
            shapes.Add(Box(x - 5.8f, 61.2f - lift, x + 5.8f, 84.8f));
        }

        shapes.Add(Box(29.2f, 29.2f, 90.8f, 74.8f));
        shapes.Add(Box(13.2f, 17.2f, 54.8f, 58.8f));

        // Trunk: the control polygon of each curve contains it, plus half of the outline.
        var half = (TrunkOutlineSize / 2) + 0.8f;
        var trunk = new List<Vector2> { TrunkStart };
        foreach (var curve in TrunkCurves(mood, motion.TrunkSwing))
        {
            trunk.AddRange([curve.Control1, curve.Control2, curve.End]);
        }

        shapes.Add(Box(trunk.Min(p => p.X) - half, trunk.Min(p => p.Y) - half, trunk.Max(p => p.X) + half, trunk.Max(p => p.Y) + half));
        shapes.Add(Box(37.2f, 23.2f, 60.8f, 52.8f, mood == TamagotchiMood.Sad ? 28 : -6, new Vector2(46, 30)));

        switch (mood)
        {
            case TamagotchiMood.Happy:
                var heart = HeartCenter(motion.AccentPhase);
                var size = HeartSize;
                shapes.Add(Box(heart.X - (size * 1.6f), heart.Y - (size * 1.1f), heart.X + (size * 1.6f), heart.Y + size));
                break;
            case TamagotchiMood.Sad:
                foreach (var mark in SleepMarks(motion.AccentPhase))
                {
                    // The text anchor is not exact across platforms, so the whole line height around it counts.
                    shapes.Add(Box(mark.Position.X - 2, mark.Position.Y - (mark.FontSize * 1.2f), mark.Position.X + mark.FontSize, mark.Position.Y + (mark.FontSize * 0.4f)));
                }

                break;
            default:
                foreach (var puff in SteamPuffs(motion.AccentPhase))
                {
                    shapes.Add(Box(puff.Center.X - puff.Radius, puff.Center.Y - puff.Radius, puff.Center.X + puff.Radius, puff.Center.Y + puff.Radius));
                }

                break;
        }

        var result = default(ElephantExtents?);
        foreach (var shape in shapes)
        {
            var extents = Transform(shape, motion);
            result = result?.Union(extents) ?? extents;
        }

        return result!.Value;
    }

    /// <summary>A conservative box of a drawn shape, before the motion is applied.</summary>
    private readonly record struct Area(Vector2 Min, Vector2 Max);

    private static Area Box(float minX, float minY, float maxX, float maxY) =>
        new(new Vector2(minX, minY), new Vector2(maxX, maxY));

    /// <summary>A box turned by <paramref name="degrees"/> around <paramref name="center"/>, approximated by its turned bounds.</summary>
    private static Area Box(float minX, float minY, float maxX, float maxY, float degrees, Vector2 center)
    {
        var corners = new[] { new Vector2(minX, minY), new Vector2(maxX, minY), new Vector2(minX, maxY), new Vector2(maxX, maxY) }
            .Select(c => Rotate(c, degrees, center))
            .ToArray();
        return new Area(new Vector2(corners.Min(c => c.X), corners.Min(c => c.Y)), new Vector2(corners.Max(c => c.X), corners.Max(c => c.Y)));
    }

    private static ElephantExtents Transform(Area box, ElephantMotion motion)
    {
        var corners = new[] { box.Min, new Vector2(box.Max.X, box.Min.Y), new Vector2(box.Min.X, box.Max.Y), box.Max }
            .Select(c => Rotate(c, motion.TiltDegrees, Pivot) + new Vector2(motion.ShiftX, motion.Lift))
            .ToArray();
        return new ElephantExtents(corners.Min(c => c.X), corners.Min(c => c.Y), corners.Max(c => c.X), corners.Max(c => c.Y));
    }

    private static Vector2 Rotate(Vector2 point, float degrees, Vector2 center)
    {
        var radians = degrees * Math.PI / 180;
        var (sin, cos) = ((float)Math.Sin(radians), (float)Math.Cos(radians));
        var d = point - center;
        return center + new Vector2((d.X * cos) - (d.Y * sin), (d.X * sin) + (d.Y * cos));
    }
}
