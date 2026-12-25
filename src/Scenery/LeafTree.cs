using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A tree in leaf: trunk, limbs, and a crown of overlapping lumpy balls.</summary>
public static class LeafTree
{
    /// <summary>
    /// Radians between one heap of leaves and the next. Close to the golden angle, so they never line up.
    /// </summary>
    const float TurnPerHeap = 2.4f;
    const int PerchesPerHeap = 6;

    static readonly Vector3 DefaultBark = Hex(0x5B4636);

    /// <param name="leaves">Colors to choose from, one per heap of leaves.</param>
    /// <param name="spread">Width of the crown as a share of the height.</param>
    /// <param name="heaps">How many balls of leaves; each costs 320 triangles.</param>
    /// <param name="detail">Of those balls: 1 costs only 80 triangles each, for trees far away.</param>
    public static void Add(Stage stage, Vector3 at, float height, Vector3[] leaves, List<Perch>? perches,
        float spread = 0.36f, int heaps = 13, Vector3? bark = null, int detail = 2)
    {
        var mesh = stage.Solid;
        var wood = (bark ?? DefaultBark).Jitter(stage.Rng, 0.1f);
        float fork = height * 0.36f;
        mesh.Tube(at + new Vector3(0, -0.3f, 0), at + new Vector3(0, fork, 0),
            height * 0.036f, height * 0.024f, 8, wood);

        for (int i = 0; i < heaps; i++)
        {
            float up = i / (float)heaps;            // 0 at the bottom of the crown, almost 1 at the top
            float angle = i * TurnPerHeap + stage.Between(-0.3f, 0.3f);
            float fromTrunk = height * spread * MathF.Sqrt(1 - up) * stage.Between(0.75f, 1);
            float level = height * (0.46f + 0.38f * up) + stage.Between(-0.2f, 0.2f);
            var center = at + OnCircle(angle, fromTrunk, level);
            var radii = new Vector3(1, 0.78f, 1) * height * stage.Between(0.12f, 0.185f);

            mesh.Tube(at + new Vector3(0, fork * 0.92f, 0), center, height * 0.018f, height * 0.008f, 4, wood,
                caps: false);
            AddHeap(stage, center, radii, leaves, detail);
            if (perches != null) AddPerches(stage, center, radii, perches);
        }
        mesh.Sway = 0;

        var crownRadii = new Vector3(spread + 0.08f, 0.36f, spread + 0.08f) * height;
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, height * 0.62f, 0), crownRadii));
    }

    static void AddHeap(Stage stage, Vector3 center, Vector3 radii, Vector3[] leaves, int detail)
    {
        var rng = stage.Rng;
        var tone = leaves[rng.Next(leaves.Length)].Jitter(rng, 0.08f);
        stage.Solid.Sway = 0.35f;
        // Lighter on top and darker below, as if the leaves shade each other.
        stage.Solid.Blob(center, radii, detail, lumpiness: 0.17f, rng.Next(),
            direction => (tone * (0.80f + 0.24f * direction.Y)).Jitter(rng, 0.09f));
    }

    /// <summary>On the surface of the leaves, facing up and mostly toward the viewer.</summary>
    static void AddPerches(Stage stage, Vector3 center, Vector3 radii, List<Perch> perches)
    {
        for (int i = 0; i < PerchesPerHeap; i++)
        {
            var outward = Vector3.Normalize(new Vector3(
                stage.Between(-1, 1), stage.Between(0.15f, 1), stage.Between(-0.3f, 1)));
            perches.Add(new Perch(center + outward * radii * 1.03f, outward));
        }
    }
}
