using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Some emperor or other in red sandstone, with sword and orb. He has ruled this quay for two hundred years and has
/// had a bird on his crown for most of them.
/// </summary>
public static class StoneKing
{
    const float PedestalTop = 1.55f;        // meters

    static readonly Vector3 Sandstone = Hex(0x94705F);
    static readonly Vector3 Weathered = Hex(0x6A4E46);

    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch>? perches)
    {
        stage.Solid.At(at, yaw, scale: 1, () =>
        {
            AddPedestal(stage.Solid);
            stage.Solid.At(new Vector3(0, PedestalTop, 0), yawDegrees: 0, scale: 1, () =>
            {
                AddRobe(stage.Solid);
                AddHead(stage.Solid);
                AddRegalia(stage.Solid);
                if (perches != null) AddPerches(stage.Solid, perches);
            });
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 1.9f, 0), new(0.95f, 2.2f, 0.95f)));
    }

    static void AddPedestal(MeshBuilder mesh)
    {
        mesh.Box(new(0, 0.12f, 0), new(1.7f, 0.30f, 1.7f), Weathered);
        mesh.Box(new(0, 0.34f, 0), new(1.4f, 0.20f, 1.4f), Sandstone);
        mesh.Box(new(0, 0.90f, 0), new(1.12f, 1.0f, 1.12f), Sandstone);
        mesh.Box(new(0, 0.90f, 0.57f), new(0.78f, 0.62f, 0.03f), Weathered);
        mesh.Box(new(0, PedestalTop - 0.08f, 0), new(1.38f, 0.16f, 1.38f), Weathered);
    }

    /// <summary>
    /// A coat to the ground, and a cloak over the shoulders. The color makes the rain: dark where it runs down.
    /// </summary>
    static void AddRobe(MeshBuilder mesh)
    {
        Vector3 Stone(float along, float up) =>
            Mix(Weathered, Sandstone, 0.45f + 0.55f * MathF.Sin(up * 9 + along * 3));
        mesh.AddLoft(
            spine: [new(0, 0, 0), new(0, 0.55f, 0.02f), new(0, 1.05f, 0), new(0, 1.42f, -0.02f), new(0, 1.60f, 0)],
            radii: [new(0.36f, 0.30f), new(0.30f, 0.25f), new(0.25f, 0.20f), new(0.33f, 0.19f), new(0.10f, 0.10f)],
            sides: 14, sideways: Vector3.UnitX, Stone);
        mesh.AddLoft(
            spine: [new(0, 0.05f, -0.16f), new(0, 0.8f, -0.12f), new(0, 1.35f, -0.08f), new(0, 1.55f, -0.03f)],
            radii: [new(0.46f, 0.20f), new(0.40f, 0.18f), new(0.36f, 0.17f), new(0.16f, 0.12f)],
            sides: 12, sideways: Vector3.UnitX, (_, _) => Weathered);
    }

    static void AddHead(MeshBuilder mesh)
    {
        mesh.Ball(new(0, 1.76f, 0.02f), new(0.125f, 0.16f, 0.14f), detail: 2, Sandstone);
        // The beard, combed for the occasion.
        mesh.AddLoft([new(0, 1.72f, 0.10f), new(0, 1.60f, 0.16f), new(0, 1.42f, 0.17f)],
            [new(0.10f, 0.06f), new(0.09f, 0.05f), new(0.015f, 0.015f)], sides: 8, Vector3.UnitX, (_, _) => Weathered);
        mesh.Box(new(0, 1.77f, 0.16f), new(0.035f, 0.08f, 0.05f), Sandstone);
        mesh.Tube(new(0, 1.84f, 0.01f), new(0, 1.96f, 0.01f), 0.145f, 0.17f, 8, Weathered);
        for (int i = 0; i < 8; i++)
        {
            var spike = Mathematics.OnCircle(i * MathF.Tau / 8, 0.155f, 1.94f) + new Vector3(0, 0, 0.01f);
            mesh.Tube(spike, spike + new Vector3(0, 0.09f, 0), 0.04f, 0, 4, Weathered);
        }
    }

    static void AddRegalia(MeshBuilder mesh)
    {
        // His right arm rests on a sword that stands in front of him, his left holds out the orb.
        mesh.Hose([new(-0.27f, 1.40f, 0), new(-0.40f, 1.12f, 0.06f), new(-0.30f, 0.98f, 0.30f)],
            [0.10f, 0.09f, 0.055f], sides: 8, Sandstone);
        mesh.Tube(new(-0.30f, 0.02f, 0.36f), new(-0.30f, 0.90f, 0.32f), 0.02f, 0.045f, 4, Weathered);
        mesh.Tube(new(-0.46f, 0.90f, 0.32f), new(-0.14f, 0.90f, 0.32f), 0.03f, 0.03f, 5, Weathered);
        mesh.Tube(new(-0.30f, 0.90f, 0.32f), new(-0.30f, 1.10f, 0.31f), 0.03f, 0.04f, 5, Weathered);

        mesh.Hose([new(0.27f, 1.40f, 0), new(0.42f, 1.14f, 0.04f), new(0.44f, 1.16f, 0.34f)],
            [0.10f, 0.09f, 0.055f], sides: 8, Sandstone);
        mesh.Ball(new(0.44f, 1.30f, 0.38f), new Vector3(0.12f), detail: 2, Weathered);
    }

    static void AddPerches(MeshBuilder mesh, List<Perch> perches)
    {
        void Offer(float x, float y, float z) => perches.Add(new Perch(mesh.ToWorld(new(x, y, z)), Vector3.UnitY));
        Offer(0, 1.96f, 0.01f);             // the crown
        Offer(0.44f, 1.42f, 0.38f);         // the orb
        Offer(0.52f, 0, 0.45f);             // his feet
        Offer(-0.56f, 0, -0.2f);
    }
}
