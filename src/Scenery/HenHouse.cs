using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A wooden house on legs, out of reach of the fox, with a ramp for the residents.</summary>
public static class HenHouse
{
    static readonly Vector3 Legs = Hex(0x85735F);
    static readonly Vector3 Trim = Hex(0xEDE6D6);

    /// <param name="yaw">Degrees: 0 turns the ramp to the viewer, more turns it to the right.</param>
    /// <param name="perches">Receives the ridge of the roof.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 boards, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1.2f, () =>
        {
            foreach (float x in new[] { -1.0f, 1.0f })
            {
                foreach (float z in new[] { -0.7f, 0.7f })
                    mesh.Box(new(x, 0.3f, z), new(0.12f, 0.9f, 0.12f), Legs);
            }
            mesh.Box(new(0, 1.25f, 0), new(2.3f, 1.2f, 1.7f), boards);
            AddOpening(mesh, new(-0.45f, 1.10f, 0.86f), width: 0.62f, height: 0.82f, Hex(0x2A211C));
            AddOpening(mesh, new(0.60f, 1.40f, 0.86f), width: 0.55f, height: 0.45f, Hex(0x53646C));
            AddRoof(mesh, boards);
            mesh.Quad(new(-0.72f, 0.70f, 0.88f), new(-0.18f, 0.70f, 0.88f), new(-0.18f, 0.02f, 2.2f),
                new(-0.72f, 0.02f, 2.2f), Legs);

            for (float x = -1.1f; x <= 1.2f; x += 0.55f)
                perches?.Add(new Perch(mesh.ToWorld(new(x, 2.55f, 0)), Vector3.UnitY));
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 1.2f, 0), new(1.9f, 1.7f, 1.6f)));
    }

    /// <summary>A door or a window: a white frame with something darker inside.</summary>
    static void AddOpening(MeshBuilder mesh, Vector3 center, float width, float height, Vector3 inside)
    {
        mesh.Box(center, new(width, height, 0.05f), Trim);
        mesh.Box(center + new Vector3(0, 0, 0.02f), new(width - 0.13f, height - 0.12f, 0.05f), inside);
    }

    static void AddRoof(MeshBuilder mesh, Vector3 boards)
    {
        var ridge = new Vector3(0, 2.55f, 0);
        var half = new Vector3(1.35f, 0, 0);
        foreach (int side in new[] { -1, 1 })
        {
            var eaves = new Vector3(0, 1.72f, side * 1.10f);
            mesh.Quad(ridge - half, ridge + half, eaves + half, eaves - half, Hex(0x5E6B62));
            float gable = side * 1.15f;
            mesh.Tri(new(gable, 1.85f, 0.85f), new(gable, 1.85f, -0.85f), new(gable, 2.53f, 0), boards);
        }
    }
}
