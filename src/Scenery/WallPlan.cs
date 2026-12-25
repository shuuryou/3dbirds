using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>
/// A window or door with a pointed top. A Gothic arch is made of two circles: each side of the opening is the center
/// of the arc that forms the other one. All lengths in meters.
/// </summary>
/// <param name="Center">Meters along the wall.</param>
/// <param name="Sill">Height of the bottom. Below the ground it is a door.</param>
/// <param name="Spring">The height at which the sides begin to bend toward each other.</param>
/// <param name="HasTracery">With slender stone bars in it, or what is left of them.</param>
public sealed record GothicOpening(float Center, float Sill, float HalfWidth, float Spring, bool HasTracery = false)
{
    public float Top => Spring + HalfWidth * MathF.Sqrt(3);

    /// <summary>Half of how wide it is at a height; 0 above and below.</summary>
    public float HalfWidthAt(float height)
    {
        if (height < Sill || height > Top) return 0;
        if (height <= Spring) return HalfWidth;
        // Pythagoras: the arc has a radius of the full width, around the foot on the other side.
        float rise = height - Spring;
        return MathF.Sqrt(4 * HalfWidth * HalfWidth - rise * rise) - HalfWidth;
    }

    /// <summary>The edge, from the left foot over the point to the right foot, as (along the wall, height).</summary>
    public IEnumerable<Vector2> Outline(int steps = 7)
    {
        yield return new Vector2(Center - HalfWidth, Sill);
        for (int i = 0; i <= steps * 2; i++)
        {
            // On the left arc the angle runs from 180 to 120 degrees, on the right one from 60 to 0.
            bool isLeft = i <= steps;
            float angle = isLeft ? MathF.PI * (1 - i / (3f * steps)) : MathF.PI * (2 * steps - i) / (3f * steps);
            float foot = isLeft ? HalfWidth : -HalfWidth;
            yield return new Vector2(Center + foot + 2 * HalfWidth * MathF.Cos(angle),
                Spring + 2 * HalfWidth * MathF.Sin(angle));
        }
        yield return new Vector2(Center + HalfWidth, Sill);
    }
}

/// <summary>
/// The drawing of a wall. Whoever builds it only has to think in two directions, along and up; <see cref="Place"/>
/// says where that is in the world. So the same mason can build a straight wall and a round tower.
/// </summary>
public sealed record WallPlan
{
    /// <summary>In meters.</summary>
    public required float Length { get; init; }

    /// <summary>From (meters along, height, meters outward from the face) to the world.</summary>
    public required Func<float, float, float, Vector3> Place { get; init; }

    /// <summary>What time has left of it: the height at every meter along.</summary>
    public required Func<float, float> Top { get; init; }
    public float Thickness { get; init; } = 0.75f;
    public GothicOpening[] Openings { get; init; } = [];
    public Vector3 Color { get; init; } = Paint.Hex(0x7C828E);

    /// <summary>How bright the stones are on the inner side, compared with the face. Little light gets into a tower.
    /// </summary>
    public float InnerShade { get; init; } = 1;

    /// <summary>A straight wall. Its face looks to the right of the way from one end to the other, seen from above.
    /// </summary>
    public static WallPlan Straight(Vector3 from, Vector3 to, Func<float, float> top)
    {
        var way = (to - from) with { Y = 0 };
        var direction = Vector3.Normalize(way);
        var outward = new Vector3(-direction.Z, 0, direction.X);
        return new WallPlan
        {
            Length = way.Length(),
            Place = (along, up, offset) => from + direction * along + outward * offset + new Vector3(0, up, 0),
            Top = top,
        };
    }

    /// <summary>A round tower: a wall that runs in a circle. It starts on the right (+X) and comes toward
    /// us.</summary>
    /// <param name="top">Gets meters along the outside, as everything in a plan.</param>
    public static WallPlan Round(Vector3 center, float radius, Func<float, float> top) => new()
    {
        Length = MathF.Tau * radius,
        Place = (along, up, offset) => center + Mathematics.OnCircle(along / radius, radius + offset, up),
        Top = top,
    };
}
