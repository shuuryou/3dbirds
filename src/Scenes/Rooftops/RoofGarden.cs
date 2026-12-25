using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Rooftops;

/// <summary>
/// Somebody's summer, left out in the rain: a folding chair, tubs with bean poles, a watering can that will not be
/// needed for a while, and a bucket where the roof leaks, or used to. It also fills the foreground, which makes
/// everything behind it look further away.
/// </summary>
static class RoofGarden
{
    /// <summary>The middle of its bottom, where the foreground is neither puddle nor plant.</summary>
    public static readonly Vector3 Bucket = new(0.4f, 0, 12);
    public const float WaterInBucket = 0.31f;       // meters; it has been raining since Tuesday

    static readonly Vector3 Zinc = Hex(0x7F8A90);
    static readonly Vector3 Cane = Hex(0x9A7F52);
    static readonly Vector3 Withered = Hex(0x7C6638);

    public static void Add(Stage stage)
    {
        PlantTub(stage, new(-6.3f, 0, 13.4f), radius: 0.52f);
        PlantTub(stage, new(-5.0f, 0, 13.9f), radius: 0.44f);
        PlantTub(stage, new(-7.5f, 0, 14.1f), radius: 0.40f);
        AddWateringCan(stage.Solid, new(-3.9f, 0, 13.7f));
        LaySlabs(stage);
        AddBucket(stage.Solid, Bucket);
        stage.Obstacles.Add(new Obstacle(Bucket, new Vector3(0.6f)));
        AddFoldingChair(stage.Solid, new(9.3f, 0, 11.6f));
    }

    /// <summary>Half a barrel of zinc, three canes tied together, and what is left of the beans.</summary>
    static void PlantTub(Stage stage, Vector3 foot, float radius)
    {
        var mesh = stage.Solid;
        var rim = foot + new Vector3(0, 0.55f, 0);
        mesh.Tube(foot, rim, radius * 0.82f, radius, 16, Zinc.Jitter(stage.Rng, 0.12f));
        mesh.Tube(rim - new Vector3(0, 0.05f, 0), rim, radius * 1.05f, radius * 1.05f, 16, Zinc * 1.1f);
        mesh.Tube(rim, rim + new Vector3(0, 0.01f, 0), radius * 0.94f, radius * 0.94f, 16, Hex(0x2B221C));

        var knot = rim + new Vector3(0, stage.Between(1.25f, 1.6f), 0);
        for (int i = 0; i < 3; i++)
        {
            var root = rim + OnCircle(i * MathF.Tau / 3 + radius * 9, radius * 0.72f);
            var beyond = knot + (knot - root) * 0.14f;
            mesh.Tube(root, beyond, 0.022f, 0.016f, 4, Cane);
            HangLeaves(stage, root, knot);
        }
    }

    static void HangLeaves(Stage stage, Vector3 root, Vector3 knot)
    {
        for (int i = 0; i < 9; i++)
        {
            var stalk = Vector3.Lerp(root, knot, stage.Between(0.15f, 0.95f));
            var tip = stalk + new Vector3(stage.Between(-0.16f, 0.16f), -stage.Between(0.10f, 0.24f),
                stage.Between(-0.12f, 0.12f));
            var side = new Vector3(stage.Between(0.03f, 0.07f), 0, stage.Between(-0.04f, 0.04f));
            var middle = Vector3.Lerp(stalk, tip, 0.45f);
            var color = Mix(Withered, Hex(0x59683A), stage.Rng.NextSingle());
            stage.Solid.Sway = 0.8f;
            stage.Solid.Quad(stalk, middle - side, tip, middle + side, color);
            stage.Solid.Sway = 0;
        }
    }

    static void AddWateringCan(MeshBuilder mesh, Vector3 foot)
    {
        var tin = Hex(0x4E7C6C);
        mesh.Tube(foot, foot + new Vector3(0, 0.42f, 0), 0.21f, 0.19f, 14, tin);
        mesh.Tube(foot + new Vector3(0, 0.42f, 0), foot + new Vector3(0, 0.425f, 0), 0.16f, 0.16f, 12, Hex(0x10161A));
        var rose = foot + new Vector3(0.58f, 0.50f, 0.08f);
        mesh.Tube(foot + new Vector3(0.16f, 0.12f, 0.02f), rose, 0.05f, 0.028f, 7, tin);
        mesh.Tube(rose, rose + new Vector3(0.07f, 0.05f, 0.01f), 0.03f, 0.09f, 9, tin * 0.9f);
        Vector3[] handle =
        [
            foot + new Vector3(-0.19f, 0.10f, 0),
            foot + new Vector3(-0.40f, 0.30f, 0),
            foot + new Vector3(-0.22f, 0.62f, 0),
            foot + new Vector3(0.12f, 0.44f, 0),
        ];
        mesh.Hose(handle, [0.022f, 0.022f], sides: 5, tin);
    }

    /// <summary>
    /// The beginning of a terrace: slabs of concrete, let into the felt. They are pale, and that is what they are for.
    /// Nobody can see a black bird on a black roof.
    /// </summary>
    static void LaySlabs(Stage stage)
    {
        const float size = 0.56f;           // meters from one to the next
        const float half = 0.265f;
        const float above = 0.012f;         // meters; at exactly the same height the two would flicker
        // The gardener had got this far when it began to rain.
        string[] rows = ["-#####-", "######-", "#######", "-#####-"];
        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < rows[row].Length; column++)
            {
                if (rows[row][column] != '#') continue;
                var middle = Bucket + new Vector3((column - 3) * size, above, (row - 1.4f) * size);
                var concrete = Hex(0x707476).Jitter(stage.Rng, 0.14f);
                stage.Solid.Quad(middle + new Vector3(-half, 0, -half), middle + new Vector3(half, 0, -half),
                    middle + new Vector3(half, 0, half), middle + new Vector3(-half, 0, half), concrete);
            }
        }
    }

    static void AddBucket(MeshBuilder mesh, Vector3 foot)
    {
        const float height = 0.42f;
        const float narrow = 0.20f;
        const float wide = 0.27f;
        var rim = foot + new Vector3(0, height, 0);
        var water = foot + new Vector3(0, WaterInBucket, 0);
        var pale = Zinc * 1.15f;
        mesh.Tube(foot, rim, narrow, wide, 18, pale, caps: false);
        mesh.Tube(water, water + new Vector3(0, 0.004f, 0), 0.25f, 0.25f, 18, Hex(0x1C252D));
        for (int i = 0; i < 18; i++)        // the edge is rolled, or one would cut one's fingers
        {
            var from = rim + OnCircle(i * MathF.Tau / 18, wide);
            var to = rim + OnCircle((i + 1) * MathF.Tau / 18, wide);
            mesh.Tube(from, to, 0.018f, 0.018f, 5, pale * 1.1f, caps: false);
        }
        Vector3[] handle =                  // folded down
        [
            rim + new Vector3(-wide, -0.03f, 0), rim + new Vector3(-0.20f, -0.10f, 0.24f),
            rim + new Vector3(0, -0.15f, 0.30f), rim + new Vector3(0.20f, -0.10f, 0.24f),
            rim + new Vector3(wide, -0.03f, 0),
        ];
        mesh.Hose(handle, [0.011f, 0.011f], sides: 5, Zinc * 0.7f);
    }

    /// <summary>
    /// Two frames that cross like scissors. Every tube runs from a foot on one side to the seat or the back on the
    /// other.
    /// </summary>
    static void AddFoldingChair(MeshBuilder mesh, Vector3 foot)
    {
        var iron = Hex(0x8E9498);
        var slats = Hex(0xA34A34);
        const float seatWidth = 0.49f;      // so that it folds away between the two long tubes, which carry the back
        mesh.At(foot, yawDegrees: -28, scale: 1.15f, () =>
        {
            foreach (float x in new[] { -0.27f, 0.27f })
            {
                mesh.Tube(new(x, 0, 0.28f), new(x, 0.98f, -0.30f), 0.018f, 0.018f, 5, iron);
                mesh.Tube(new(x * 0.9f, 0, -0.32f), new(x * 0.9f, 0.50f, 0.24f), 0.018f, 0.018f, 5, iron);
            }
            mesh.Tube(new(-0.27f, 0.10f, 0.22f), new(0.27f, 0.10f, 0.22f), 0.014f, 0.014f, 4, iron);
            mesh.Tube(new(-0.24f, 0.10f, -0.22f), new(0.24f, 0.10f, -0.22f), 0.014f, 0.014f, 4, iron);
            for (int i = 0; i < 5; i++)
                mesh.Box(new(0, 0.50f, 0.24f - i * 0.095f), new(seatWidth, 0.022f, 0.075f), slats);
            for (int i = 0; i < 3; i++)
                mesh.Box(new(0, 0.72f + i * 0.10f, -0.155f - i * 0.058f), new(0.60f, 0.075f, 0.022f), slats);
        });
    }
}
