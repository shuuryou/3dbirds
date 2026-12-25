using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Ivy on a wall. It climbs from the foot in broad tongues, and is thick there and thin at the tips. Every leaf hangs
/// like a tile on a roof, overlapping the one below, and that is all it takes to look like ivy.
/// </summary>
public static class Ivy
{
    static readonly Vector3 Leaf = Hex(0x46604C);

    /// <param name="from">Meters along the wall where it begins.</param>
    /// <param name="to">And where it ends.</param>
    /// <param name="height">How far the longest tongues have climbed, in meters.</param>
    /// <param name="leaves">Two triangles each.</param>
    public static void Add(Stage stage, WallPlan plan, float from, float to, float height, int leaves)
    {
        float seed = stage.Between(0, 100);
        const int mostTries = 6;
        for (int i = 0; i < leaves * mostTries && leaves > 0; i++)
        {
            float along = stage.Between(from, to);
            float share = stage.Rng.NextSingle();
            float reach = height * (0.25f + 0.75f * SmoothStep(0.25f, 0.75f, Noise(along * 0.75f + seed, 3)));
            float fadeAtSides = SmoothStep(from, from + 0.8f, along) * SmoothStep(to, to - 0.8f, along);
            float up = share * reach * fadeAtSides;
            if (up > plan.Top(along) + 0.25f) continue;
            if (plan.Openings.Any(opening => MathF.Abs(along - opening.Center) < opening.HalfWidthAt(up))) continue;
            AddLeaf(stage, plan, along, up, size: stage.Between(0.12f, 0.24f) * (1.15f - 0.4f * share));
            leaves--;
        }
    }

    static void AddLeaf(Stage stage, WallPlan plan, float along, float up, float size)
    {
        var spot = plan.Place(along, up, 0.10f);
        var outward = Vector3.Normalize(plan.Place(along, up, 1) - plan.Place(along, up, 0));
        var sideways = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, outward));
        float turn = stage.Between(-0.7f, 0.7f);
        var down = -Vector3.UnitY * MathF.Cos(turn) + sideways * MathF.Sin(turn);
        var across = Vector3.Cross(down, outward);

        var stalk = spot;
        var tip = spot + down * size * 1.5f + outward * stage.Between(0.05f, 0.16f);
        var left = spot + down * size * 0.5f - across * size * 0.75f + outward * 0.05f;
        var right = spot + down * size * 0.5f + across * size * 0.75f + outward * 0.05f;
        var color = Leaf.Jitter(stage.Rng, 0.30f);
        var mesh = stage.Solid;
        mesh.Sway = 0.12f;
        mesh.Tri(stalk, left, tip, color * 1.1f);
        mesh.Tri(stalk, tip, right, color * 0.85f);
        mesh.Sway = 0;
    }
}
