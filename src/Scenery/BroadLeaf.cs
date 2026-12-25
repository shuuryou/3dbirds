using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Scenery;

/// <summary>The outline and the habit of one kind of large leaf. In leaf lengths and radians.</summary>
/// <param name="Outline">Half the width at even steps from the stalk to the tip.</param>
/// <param name="Droop">How far the leaf has turned toward the ground by the time it reaches its tip.</param>
/// <param name="Fold">How much both halves are raised from the midrib, like an open book.</param>
/// <param name="Splits">How many times the edge is cut in on either side, as on a Swiss cheese plant.</param>
public sealed record LeafKind(float[] Outline, float Droop, float Fold = 0.25f, int Splits = 0)
{
    public static readonly LeafKind Banana =
        new([0.02f, 0.11f, 0.15f, 0.16f, 0.16f, 0.14f, 0.09f, 0], Droop: 1.5f, Fold: 0.35f);
    public static readonly LeafKind Heart =
        new([0.16f, 0.36f, 0.40f, 0.36f, 0.28f, 0.18f, 0.08f, 0], Droop: 1.0f, Fold: 0.20f);
    public static readonly LeafKind CheesePlant =
        new([0.16f, 0.40f, 0.46f, 0.45f, 0.40f, 0.30f, 0.16f, 0], Droop: 1.1f, Fold: 0.15f, Splits: 5);
    public static readonly LeafKind Lance =
        new([0.01f, 0.05f, 0.08f, 0.09f, 0.08f, 0.06f, 0.03f, 0], Droop: 1.3f, Fold: 0.45f);
}

/// <summary>
/// The large leaves of the rain forest. In the shade of the trees the plants compete for light with sheer surface,
/// and every leaf ends in a drip tip that gets rid of the rain.
/// </summary>
public static class BroadLeaf
{
    /// <summary>
    /// The angle between one leaf and the next, in radians. Many plants really use it: the golden angle never comes
    /// back to the same direction, so no leaf sits exactly in the shadow of an older one.
    /// </summary>
    const float GoldenAngle = 2.39996f;

    /// <summary>A whole plant: leaves on stalks around one root, the young upright and the old hanging.</summary>
    /// <param name="stalk">Length of the stalks in meters; the leaves come on top of that.</param>
    /// <param name="detail">Steps along each leaf; every step costs 8 triangles.</param>
    public static void AddPlant(Stage stage, Vector3 at, LeafKind kind, int leaves, float length, float stalk,
        Vector3 color, int detail = 8)
    {
        float turn = stage.Between(0, MathF.Tau);
        for (int i = 0; i < leaves; i++)
        {
            float age = (i + 0.5f) / leaves;                                    // 0 is the youngest
            float yaw = turn + i * GoldenAngle + stage.Between(-0.2f, 0.2f);
            float rise = float.Lerp(1.35f, 0.35f, age) + stage.Between(-0.1f, 0.1f);
            var direction = new Vector3(MathF.Cos(yaw) * MathF.Cos(rise), MathF.Sin(rise),
                MathF.Sin(yaw) * MathF.Cos(rise));
            var root = at + direction * stalk * stage.Between(0.8f, 1.1f);
            var bend = at + new Vector3(direction.X * 0.35f, direction.Y * 0.7f, direction.Z * 0.35f) * stalk;
            var shade = color.Jitter(stage.Rng, 0.16f);

            var mesh = stage.Solid;
            mesh.Sway = 0.35f;
            float thickness = 0.012f + 0.014f * length;
            mesh.Tube(at, bend, thickness * 1.3f, thickness, 4, shade * 0.75f, caps: false);
            mesh.Tube(bend, root, thickness, thickness * 0.8f, 4, shade * 0.85f, caps: false);
            Add(mesh, root, yaw, rise * 0.7f, length * stage.Between(0.8f, 1.1f), kind, shade, detail);
            mesh.Sway = 0;
        }
    }

    /// <summary>One leaf.</summary>
    /// <param name="yaw">Radians: 0 points to the right, a quarter turn toward the viewer.</param>
    /// <param name="rise">Radians above level at the stalk.</param>
    public static void Add(MeshBuilder mesh, Vector3 root, float yaw, float rise, float length, LeafKind kind,
        Vector3 color, int detail = 8)
    {
        const int across = 4;
        int rows = kind.Splits > 0 ? kind.Splits * 4 : detail;
        var midrib = BendMidrib(root, yaw, rise, length, kind.Droop, rows);
        var sideways = new Vector3(MathF.Sin(yaw), 0, -MathF.Cos(yaw));

        Vector3 Point(float u, float v)
        {
            float side = Math.Clamp(u, 0, 1) * 2 - 1;
            float halfWidth = Sample(kind.Outline, v) * length * (1 - CutAt(kind, v));
            var middle = PointOnCurve(midrib, v * rows);
            // Up from the midrib, and over again toward the edge.
            float lift = kind.Fold * MathF.Abs(side) * (1 - 0.6f * MathF.Abs(side)) * halfWidth;
            return middle + sideways * (side * halfWidth) + new Vector3(0, lift, 0);
        }

        Vector3 Shade(float u, float v, Vector3 normal)
        {
            float fromMidrib = MathF.Abs(u * 2 - 1);
            if (fromMidrib < 0.1f) return Vector3.Lerp(color, new Vector3(0.75f, 0.85f, 0.45f), 0.40f);
            float veins = MathF.Sin((v * 9 - fromMidrib * 1.2f) * MathF.Tau);
            return color * (0.94f + 0.09f * veins - 0.14f * fromMidrib);
        }

        mesh.AddSurface(across, rows, Point, Shade);
    }

    /// <summary>0 where the edge is whole, up to 0.6 in the depth of a split.</summary>
    static float CutAt(LeafKind kind, float v)
    {
        if (kind.Splits == 0) return 0;
        float wave = MathF.Cos((v * kind.Splits - 0.25f) * MathF.Tau);
        return 0.62f * SmoothStep(0.3f, 1, wave) * SmoothStep(0.08f, 0.2f, v);
    }

    /// <summary>Walks along the leaf in small steps, and points a little further down with each of them.</summary>
    static Vector3[] BendMidrib(Vector3 root, float yaw, float rise, float length, float droop, int steps)
    {
        var points = new Vector3[steps + 1];
        points[0] = root;
        for (int i = 1; i <= steps; i++)
        {
            float place = (i - 0.5f) / steps;
            float angle = rise - droop * MathF.Pow(place, 1.4f);
            var direction = new Vector3(MathF.Cos(yaw) * MathF.Cos(angle), MathF.Sin(angle),
                MathF.Sin(yaw) * MathF.Cos(angle));
            points[i] = points[i - 1] + direction * (length / steps);
        }
        return points;
    }
}
