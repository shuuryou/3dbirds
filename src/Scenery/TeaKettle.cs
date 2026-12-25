using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The cast-iron kettle in which the water for the tea is boiled. It is covered in small round knobs.
/// </summary>
public static class TeaKettle
{
    static readonly Vector3 Iron = Hex(0x34373C);
    static readonly Vector3 WornIron = Hex(0x5A5450);
    static readonly Vector3 Brass = Hex(0xB08A48);

    /// <summary>From the bottom to the neck, as (radius, height), for a kettle that is one unit wide.</summary>
    static readonly Vector2[] Outline =
        [new(0.20f, 0), new(0.40f, 0.10f), new(0.50f, 0.27f), new(0.45f, 0.45f), new(0.28f, 0.57f), new(0.22f, 0.61f)];

    /// <summary>Around the origin, standing on it.</summary>
    public static void Add(MeshBuilder mesh)
    {
        // A pot is an outline that is turned about an axis: u goes around, v goes up along the outline.
        mesh.AddSurface(20, 12,
            (u, v) =>
            {
                var place = OutlineAt(1 - v);
                return OnCircle(-u * MathF.Tau, place.X, place.Y);
            },
            (_, v, _) => Mix(Iron, WornIron, SmoothStep(0.55f, 1, v)));
        for (int row = 0; row < 3; row++)
        {
            const int knobs = 14;
            var place = OutlineAt(0.46f + 0.11f * row);
            for (int i = 0; i < knobs; i++)
            {
                var spot = OnCircle((i + row % 2 * 0.5f) * MathF.Tau / knobs, place.X, place.Y);
                mesh.Ball(spot, new(0.022f), detail: 0, WornIron * 1.15f);
            }
        }
        mesh.Tube(new(0, 0.60f, 0), new(0, 0.64f, 0), 0.24f, 0.20f, 14, Brass);
        mesh.Ball(new(0, 0.685f, 0), new(0.045f, 0.05f, 0.045f), detail: 1, Brass);
        foreach (int side in new[] { -1, 1 })
            AddRing(mesh, new(side * 0.46f, 0.44f, 0));
    }

    static Vector2 OutlineAt(float t)
    {
        var point = PointOnCurve(Outline, place => new Vector3(place, 0), Math.Clamp(t, 0, 1) * (Outline.Length - 1));
        return new Vector2(point.X, point.Y);
    }

    /// <summary>To lift it by, with a hook through each.</summary>
    static void AddRing(MeshBuilder mesh, Vector3 at)
    {
        const int pieces = 8;
        for (int i = 0; i < pieces; i++)
        {
            Vector3 Point(int number)
            {
                var (sin, cos) = MathF.SinCos(number * MathF.Tau / pieces);
                return at + new Vector3(0, sin * 0.085f, cos * 0.085f);
            }

            mesh.Tube(Point(i), Point(i + 1), 0.018f, 0.018f, 4, WornIron, caps: false);
        }
    }
}
