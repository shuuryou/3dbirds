using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A shed of old doors and window frames where somebody keeps racing pigeons, high above the street and away from the
/// family. The shutters are closed for the night, and it is the warmest corner of the whole roof.
/// </summary>
public static class PigeonLoft
{
    static readonly Vector3 Paint = Hex(0x4F7A78);
    static readonly Vector3 PalePaint = Hex(0xA9A58E);
    static readonly Vector3 Dark = Hex(0x14161A);

    /// <param name="foot">Middle of the front, on the roof. About 3.6 meters wide.</param>
    public static void Add(Stage stage, Vector3 foot, float yaw, List<Perch>? perches)
    {
        const float width = 3.6f;
        const float depth = 2.0f;
        const float floor = 0.55f;
        const float front = 2.25f;              // height of the front wall; the roof falls toward the back
        const float back = 1.75f;
        var mesh = stage.Solid;
        var toWorld = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(foot);

        mesh.At(toWorld, () =>
        {
            foreach (float x in new[] { -1.6f, 0, 1.6f })
            {
                foreach (float z in new[] { -0.2f, -depth + 0.2f })
                    mesh.Box(new(x, floor / 2, z), new(0.14f, floor, 0.14f), Hex(0x4A4038));
            }
            mesh.Box(new(0, floor + 0.05f, -depth / 2), new(width, 0.10f, depth), Hex(0x4A4038));
            AddBoards(stage, width, floor + 0.1f, floor + front, z: 0);
            foreach (float x in new[] { -width / 2, width / 2 })
            {
                mesh.Quad(new(x, floor, 0), new(x, floor, -depth), new(x, floor + back, -depth),
                    new(x, floor + front, 0), Paint * 0.8f);
            }
            // Tarred felt on the roof, and a gutter that has given up.
            const float eaves = width / 2 + 0.2f;
            const float high = floor + front + 0.10f;
            mesh.Quad(new(-eaves, high, 0.35f), new(eaves, high, 0.35f), new(eaves, floor + back, -depth - 0.2f),
                new(-eaves, floor + back, -depth - 0.2f), Hex(0x33353A));
            mesh.Box(new(0, floor + front + 0.05f, 0.35f), new(width + 0.4f, 0.12f, 0.05f), PalePaint);
            AddLandingHoles(mesh, floor);
            AddDoor(mesh, floor);
        });

        stage.Obstacles.Add(new Obstacle(Vector3.Transform(new Vector3(0, 1.4f, -depth / 2), toWorld),
            new(width / 2 + 0.2f, 1.9f, depth / 2 + 0.4f)));
        if (perches == null) return;
        for (float x = -1.6f; x <= 1.6f; x += 0.8f)
        {
            var edge = Vector3.Transform(new Vector3(x, floor + front + 0.11f, 0.33f), toWorld);
            perches.Add(new Perch(edge, Vector3.UnitY, Facing: Vector3.UnitZ));
        }
    }

    static void AddBoards(Stage stage, float width, float bottom, float top, float z)
    {
        const int boards = 15;
        for (int i = 0; i < boards; i++)
        {
            float left = -width / 2 + i * width / boards;
            float right = left + width / boards - 0.02f;
            stage.Solid.Quad(new(left, bottom, z), new(right, bottom, z), new(right, top, z), new(left, top, z),
                Paint.Jitter(stage.Rng, 0.16f));
        }
        stage.Solid.Box(new(0, (bottom + top) / 2, z - 0.05f), new(width, top - bottom, 0.06f), Dark);
    }

    /// <summary>Six front doors over two landing boards. The owners fly home to them from Belgium.</summary>
    static void AddLandingHoles(MeshBuilder mesh, float floor)
    {
        for (int i = 0; i < 6; i++)
        {
            float x = -1.5f + (i % 3) * 0.52f;
            float y = floor + 0.85f + i / 3 * 0.66f;
            mesh.Box(new(x, y, 0.03f), new(0.38f, 0.44f, 0.06f), PalePaint);
            mesh.Box(new(x, y - 0.02f, 0.05f), new(0.28f, 0.34f, 0.06f), Dark);
        }
        foreach (float y in new[] { floor + 0.58f, floor + 1.24f })
            mesh.Box(new(-0.98f, y, 0.20f), new(1.7f, 0.05f, 0.42f), PalePaint * 0.8f);
    }

    static void AddDoor(MeshBuilder mesh, float floor)
    {
        mesh.Box(new(1.05f, floor + 1.08f, 0.03f), new(0.95f, 1.90f, 0.06f), PalePaint);
        mesh.Box(new(1.05f, floor + 0.62f, 0.05f), new(0.75f, 0.80f, 0.06f), Paint * 0.7f);
        mesh.Glow = 0.55f;
        mesh.Box(new(1.05f, floor + 1.55f, 0.05f), new(0.70f, 0.66f, 0.06f), Hex(0xFF9A48));
        mesh.Glow = 0;
        // Chicken wire in front of the window.
        for (float x = 0.76f; x < 1.4f; x += 0.14f)
            mesh.Box(new(x, floor + 1.55f, 0.09f), new(0.02f, 0.66f, 0.01f), Dark);
        for (float y = 1.28f; y < 1.9f; y += 0.14f)
            mesh.Box(new(1.05f, floor + y, 0.09f), new(0.70f, 0.02f, 0.01f), Dark);
    }
}
