using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Market;

/// <summary>
/// The fountain on the square was left running a day too long. Where the water came down there are now curtains of ice
/// around the bowl, and on top of the pillar the stone knight wears a hat that nobody gave him.
/// </summary>
static class FrozenFountain
{
    const float BasinRadius = 1.75f;        // meters
    const float BasinHeight = 0.75f;
    const float BowlRadius = 0.78f;
    const float BowlHeight = 1.85f;

    static readonly Vector3 Sandstone = Hex(0x9C8274);
    static readonly Vector3 Snow = Hex(0xE9EFFB);
    static readonly Vector3 IceColor = Hex(0x9CC4E4);

    public static void Add(Stage stage, Vector3 at, List<Perch> perches)
    {
        var mesh = stage.Solid;
        mesh.At(Matrix4x4.CreateTranslation(at), () =>
        {
            mesh.Tube(new(0, -0.2f, 0), new(0, BasinHeight, 0), BasinRadius, BasinRadius * 1.04f, 8, Sandstone);
            // Snow in the basin, higher in the middle, and a soft white rim.
            mesh.AddSurface(24, 6, (u, v) => OnCircle(-u * MathF.Tau, BasinRadius * 1.08f * v,
                    BasinHeight + 0.20f * MathF.Sqrt(MathF.Max(1 - v * v, 0)) + 0.05f * Noise(u * 9, v * 5)),
                (_, _, _) => Snow);
            mesh.Tube(new(0, 0, 0), new(0, 2.7f, 0), 0.26f, 0.20f, 8, Sandstone);
            mesh.Tube(new(0, BowlHeight - 0.35f, 0), new(0, BowlHeight, 0), 0.25f, BowlRadius, 12, Sandstone * 1.1f);
            mesh.Ball(new(0, BowlHeight, 0), new(BowlRadius * 1.02f, 0.17f, BowlRadius * 1.02f), detail: 2, Snow);
            AddKnight(mesh);
        });
        AddIce(stage, at);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 1.4f, 0), new(1.9f, 1.9f, 1.9f)));
        for (int i = 0; i < 9; i++)
        {
            float angle = i * MathF.Tau / 9 + 0.2f;
            var spot = at + OnCircle(angle, BasinRadius * 0.98f, BasinHeight + 0.045f);
            if (MathF.Sin(angle) > -0.6f) perches.Add(new Perch(spot, Vector3.UnitY));
        }
    }

    static void AddKnight(MeshBuilder mesh)
    {
        mesh.Tube(new(0, 2.7f, 0), new(0, 3.35f, 0), 0.24f, 0.17f, 8, Sandstone * 1.1f);
        mesh.Ball(new(0, 3.36f, 0), new(0.25f, 0.16f, 0.16f), detail: 1, Sandstone * 1.1f);
        mesh.Ball(new(0, 3.62f, 0), new(0.145f, 0.17f, 0.15f), detail: 2, Sandstone * 1.15f);
        mesh.Ball(new(0, 3.80f, 0), new(0.19f, 0.15f, 0.19f), detail: 2, Snow);
        mesh.Tube(new(0.30f, 2.62f, 0.12f), new(0.30f, 4.05f, 0.10f), 0.022f, 0.018f, 5, Sandstone * 0.8f);
        mesh.Ball(new(-0.24f, 3.05f, 0.14f), new(0.15f, 0.20f, 0.05f), detail: 1, Sandstone * 0.95f);
    }

    /// <summary>Icicles of all lengths, side by side. Drawn as something glossy, so that the lamps run down them.
    /// </summary>
    static void AddIce(Stage stage, Vector3 at)
    {
        const int icicles = 38;
        var ice = new MeshBuilder { Glow = 0.10f };
        for (int i = 0; i < icicles; i++)
        {
            float angle = i * MathF.Tau / icicles;
            float length = 0.30f + 0.85f * Noise(i * 0.55f, 3);
            var root = OnCircle(angle, BowlRadius * 0.98f, BowlHeight + 0.03f);
            var tip = root - new Vector3(0, length, 0);
            ice.Tube(root, Vector3.Lerp(root, tip, 0.4f), 0.085f, 0.065f, 6, IceColor, caps: false);
            ice.Tube(Vector3.Lerp(root, tip, 0.4f), tip, 0.065f, 0.004f, 6, IceColor, caps: false);
        }
        stage.Props.Add(new Prop(ice, _ => Matrix4x4.CreateTranslation(at), SurfaceKind.Glossy));
    }
}
