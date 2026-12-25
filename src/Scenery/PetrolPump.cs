using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A petrol pump from the days when it had a face: a round dial, a hose for an arm, and a lit glass globe for a head,
/// so that one could see from miles away whether there was anybody at home. Faces +Z.
/// </summary>
public static class PetrolPump
{
    const float BodyTop = 1.85f;
    const float GlobeHeight = 2.32f;

    static readonly Vector3 Cream = Hex(0xE4D9BE);
    static readonly Vector3 Chrome = Hex(0xB9B6B0);
    static readonly Vector3 Rubber = Hex(0x231F20);
    static readonly Vector3 GlobeLight = Hex(0xFFE9B8);

    /// <param name="yaw">Degrees: 0 faces the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 paint, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1.15f, () =>
        {
            mesh.Box(new(0, 0.05f, 0), new(1.5f, 0.24f, 1.1f), Hex(0x8F867B));         // the island it stands on
            AddBody(mesh, paint);
            AddDial(mesh);
            AddHose(mesh);
            AddGlobe(mesh, paint);
            stage.Lamps.Add(new Lamp(mesh.ToWorld(new(0, GlobeHeight + 0.1f, 0.5f)), GlobeLight, 7, Reach: 8));
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 1.3f, 0), new(0.7f, 1.7f, 0.7f)));
        perches?.Add(new Perch(at + new Vector3(0, (GlobeHeight + 0.345f) * 1.15f, 0), Vector3.UnitY));
    }

    static void AddBody(MeshBuilder mesh, Vector3 paint)
    {
        mesh.Box(new(0, 0.28f, 0), new(0.78f, 0.26f, 0.60f), paint * 0.7f);
        mesh.Box(new(0, 1.0f, 0), new(0.70f, 1.3f, 0.52f), paint);
        // Shoulders: a half cylinder on top, front to back.
        mesh.Tube(new(0, 1.55f, -0.26f), new(0, 1.55f, 0.26f), 0.35f, 0.35f, 18, paint);
        mesh.Box(new(0, 0.80f, 0.27f), new(0.50f, 0.62f, 0.02f), Cream);
        foreach (int side in new[] { -1, 1 })
            mesh.Tube(new(side * 0.35f, 0.42f, 0.26f), new(side * 0.35f, 1.55f, 0.26f), 0.022f, 0.022f, 5, Chrome);
    }

    static void AddDial(MeshBuilder mesh)
    {
        var center = new Vector3(0, 1.52f, 0.26f);
        mesh.Tube(center, center + new Vector3(0, 0, 0.04f), 0.27f, 0.27f, 20, Chrome);
        mesh.Glow = 0.35f;
        mesh.Tube(center + new Vector3(0, 0, 0.04f), center + new Vector3(0, 0, 0.05f), 0.23f, 0.23f, 20, Cream);
        mesh.Glow = 0;
        var front = center + new Vector3(0, 0, 0.06f);
        for (int mark = 0; mark < 12; mark++)
        {
            float angle = mark * MathF.Tau / 12;
            var direction = new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0);
            mesh.Tube(front + direction * 0.16f, front + direction * 0.21f, 0.010f, 0.010f, 3, Rubber);
        }
        mesh.Tube(front, front + new Vector3(0.10f, 0.11f, 0), 0.014f, 0.008f, 3, Hex(0xB03A2E));
    }

    static void AddHose(MeshBuilder mesh)
    {
        Vector3[] path = [new(0.35f, 1.35f, 0), new(0.55f, 1.15f, 0.06f), new(0.62f, 0.55f, 0.12f),
            new(0.50f, 0.42f, 0.2f), new(0.46f, 0.80f, 0.2f), new(0.42f, 1.12f, 0.18f)];
        mesh.AddLoft(path, [.. path.Select(_ => new Vector2(0.032f))], sides: 6, Vector3.UnitZ, (_, _) => Rubber);
        mesh.Tube(new(0.42f, 1.10f, 0.18f), new(0.40f, 1.36f, 0.16f), 0.045f, 0.03f, 6, Chrome);
    }

    /// <summary>Milky glass with a star on it, lit from inside.</summary>
    static void AddGlobe(MeshBuilder mesh, Vector3 paint)
    {
        mesh.Tube(new(0, BodyTop - 0.02f, 0), new(0, BodyTop + 0.16f, 0), 0.20f, 0.13f, 12, Chrome);
        var center = new Vector3(0, GlobeHeight, 0);
        mesh.Glow = 1.0f;
        mesh.Ball(center, new(0.34f, 0.34f, 0.17f), detail: 2, GlobeLight);
        mesh.Glow = 0.25f;
        var front = center + new Vector3(0, 0, 0.165f);
        for (int point = 0; point < 5; point++)
        {
            float angle = MathF.Tau * (point / 5f + 0.25f);
            var tip = new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0) * 0.20f;
            var side = new Vector3(-MathF.Sin(angle), MathF.Cos(angle), 0) * 0.06f;
            mesh.Tri(front + tip * 0.2f + side, front + tip * 0.2f - side, front + tip, paint);
            mesh.Tri(front, front + tip * 0.2f + side * 1.3f, front + tip * 0.2f - side * 1.3f, paint);
        }
        mesh.Glow = 0;
    }
}
