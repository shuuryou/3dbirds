using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Scenery;

/// <summary>
/// White gravel, raked into lines as in a Zen garden: straight ones for still water, and rings around every rock, as
/// if it were an island. The gravel itself is only the color of the ground. What we see of the raking is how the sun
/// falls on it, so all this makes is long low ridges.
/// </summary>
public static class RakedGravel
{
    const float Gap = 0.40f;                // meters from one ridge to the next
    const float Height = 0.05f;
    const float Piece = 0.6f;               // length of one piece of a ridge
    const int Rings = 4;

    /// <param name="from">One corner of the rectangle in which to rake, as (x, z). <paramref name="to"/> is the
    /// other.</param>
    /// <param name="isGravel">Asked at every piece: does the court reach here, or is this moss already?</param>
    /// <param name="rocks">What to rake around: (x, z, radius).</param>
    public static void Add(Stage stage, Vector2 from, Vector2 to, Func<float, float, bool> isGravel, Vector3[] rocks,
        Vector3 color)
    {
        bool IsInRings(float x, float z) =>
            rocks.Any(rock => Vector2.Distance(new(x, z), new(rock.X, rock.Y)) < rock.Z + (Rings + 0.6f) * Gap);

        for (float z = from.Y; z < to.Y; z += Gap)
        {
            for (float x = from.X; x < to.X; x += Piece)
            {
                if (!isGravel(x, z) || !isGravel(x + Piece, z) || IsInRings(x + Piece / 2, z)) continue;
                AddRidge(stage, new(x, z), new(x + Piece, z), new Vector2(0, 1), new Vector2(0, 1), color);
            }
        }
        foreach (var rock in rocks)
        {
            for (int ring = 1; ring <= Rings; ring++)
                AddRing(stage, new(rock.X, rock.Y), rock.Z + ring * Gap, isGravel, color);
        }
    }

    static void AddRing(Stage stage, Vector2 center, float radius, Func<float, float, bool> isGravel, Vector3 color)
    {
        int pieces = (int)(radius * MathF.Tau / (Piece * 0.6f));
        for (int i = 0; i < pieces; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / pieces);
            var (nextSin, nextCos) = MathF.SinCos((i + 1) * MathF.Tau / pieces);
            var outward = new Vector2(cos, sin);
            var nextOutward = new Vector2(nextCos, nextSin);
            var start = center + outward * radius;
            if (isGravel(start.X, start.Y))
                AddRidge(stage, start, center + nextOutward * radius, outward, nextOutward, color);
        }
    }

    /// <summary>
    /// Two slopes that meet at the top. The normals lean further over than the slopes really do: a ridge of four
    /// centimeters would hardly show from thirty meters away.
    /// </summary>
    static void AddRidge(Stage stage, Vector2 start, Vector2 end, Vector2 across, Vector2 nextAcross, Vector3 color)
    {
        Vector3 Ground(Vector2 at, float up) => stage.OnGround(at.X, at.Y) + new Vector3(0, up, 0);

        foreach (int side in new[] { -1, 1 })
        {
            var normal = Vector3.Normalize(new Vector3(side * across.X * 1.0f, 1, side * across.Y * 1.0f));
            var nextNormal = Vector3.Normalize(new Vector3(side * nextAcross.X * 1.0f, 1, side * nextAcross.Y * 1.0f));
            var top = Ground(start, Height);
            var nextTop = Ground(end, Height);
            var foot = Ground(start + across * side * Gap * 0.42f, 0.006f);
            var nextFoot = Ground(end + nextAcross * side * Gap * 0.42f, 0.006f);
            var mesh = stage.Solid;
            mesh.Raw(top, normal, color, default);
            mesh.Raw(foot, normal, color, default);
            mesh.Raw(nextFoot, nextNormal, color, default);
            mesh.Raw(top, normal, color, default);
            mesh.Raw(nextFoot, nextNormal, color, default);
            mesh.Raw(nextTop, nextNormal, color, default);
        }
    }
}
