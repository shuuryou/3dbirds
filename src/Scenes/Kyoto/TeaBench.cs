using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Kyoto;

/// <summary>
/// A bench with a red cloth under a red paper umbrella, a kettle on the fire, and a plate of dango: rice dumplings on a
/// stick, pink, white and green. Somebody is about to look at the blossom, and has only gone to fetch the tea.
/// </summary>
static class TeaBench
{
    const float Height = 0.72f;             // meters
    const float UmbrellaRadius = 2.15f;

    static readonly Vector3 RedCloth = Hex(0xC23030);
    static readonly Vector3 PaleWood = Hex(0xC9A878);

    /// <summary>From the foot of the bench to the near end of the third stick on the plate, the one that is not made
    /// here: it belongs to the cameo.</summary>
    public static readonly Vector3 ThirdStick = new(-0.95f, Height + 0.13f, 0.28f);

    /// <summary>
    /// The kettle on its fire, as seen from the foot of the bench: a safe distance from all that paper.
    /// </summary>
    public static readonly Vector3 Kettle = new(-3.5f, 0, -1.0f);

    public static void Add(Stage stage, Vector3 at, List<Perch> perches)
    {
        var mesh = stage.Solid;
        mesh.At(Matrix4x4.CreateTranslation(at), () =>
        {
            AddBench(mesh);
            AddUmbrella(mesh, new(0.95f, 0, -0.85f));
            AddPlate(mesh, ThirdStick + new Vector3(0, -0.10f, -0.24f));
            AddCup(mesh, new(-0.15f, Height, 0.15f));
            AddCup(mesh, new(0.25f, Height, 0.25f));
        });
        AddFire(stage, at + Kettle);
        AddPerches(at, perches);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0.7f, 1.6f, -0.6f), new(1.9f, 1.8f, 1.6f)));
    }

    static void AddBench(MeshBuilder mesh)
    {
        foreach (int x in new[] { -1, 1 })
        {
            foreach (int z in new[] { -1, 1 })
                mesh.Box(new(x * 1.2f, Height / 2, z * 0.45f), new(0.12f, Height, 0.12f), PaleWood * 0.8f);
        }
        mesh.Box(new(0, Height - 0.09f, 0), new(3.0f, 0.12f, 1.2f), PaleWood);
        // The cloth is one sheet that lies on the bench and hangs over its front.
        mesh.AddSurface(24, 8,
            (u, v) =>
            {
                float x = (u - 0.5f) * 2.7f;
                float down = MathF.Max(0, v - 0.6f) / 0.4f;
                float wave = 0.035f * MathF.Sin(u * 38) * down;
                return down > 0
                    ? new Vector3(x, Height - down * 0.42f, 0.64f + wave)
                    : new Vector3(x, Height, -0.58f + v / 0.6f * 1.2f);
            },
            (_, _, _) => RedCloth);
    }

    /// <summary>Oiled paper on ribs of bamboo. The white ring is the only decoration, and all that it needs.</summary>
    static void AddUmbrella(MeshBuilder mesh, Vector3 at)
    {
        const int panels = 20;
        const float top = 3.75f;
        mesh.Tube(at, at + new Vector3(0, top, 0), 0.05f, 0.04f, 7, Hex(0x5A3A2C));
        mesh.Box(at + new Vector3(0, 0.08f, 0), new(0.7f, 0.16f, 0.7f), Hex(0x5A3A2C));
        Vector2[] bands = [new(0, 0), new(0.55f, -0.17f), new(0.72f, -0.24f), new(1, -0.36f)];
        for (int panel = 0; panel < panels; panel++)
        {
            for (int band = 1; band < bands.Length; band++)
            {
                Vector3 Rim(Vector2 place, int number) => at + new Vector3(0, top, 0)
                    + OnCircle(number * MathF.Tau / panels, place.X * UmbrellaRadius, place.Y * UmbrellaRadius);
                var color = band == 2 ? Hex(0xF3E6D8) : Hex(0xCF3A30) * (panel % 2 == 0 ? 1 : 0.93f);
                mesh.Glow = 0.12f;              // the sun shines through the paper
                mesh.Quad(Rim(bands[band - 1], panel), Rim(bands[band - 1], panel + 1), Rim(bands[band], panel + 1),
                    Rim(bands[band], panel), color);
                mesh.Glow = 0;
            }
        }
        mesh.Tube(at + new Vector3(0, top - 0.08f, 0), at + new Vector3(0, top + 0.16f, 0), 0.13f, 0.07f, 8,
            Hex(0x3A2A24));
    }

    static void AddPlate(MeshBuilder mesh, Vector3 at)
    {
        mesh.Tube(at, at + new Vector3(0, 0.05f, 0), 0.24f, 0.44f, 16, Hex(0x2E3F5E));
        foreach (float x in new[] { 0.14f, 0.30f })
        {
            var near = at + new Vector3(x - 0.02f, 0.10f, 0.26f);
            foreach (var (spot, color) in Dango.Dumplings(near, new Vector3(0.12f, 0, -1)))
                mesh.Ball(spot, new(Dango.Radius), detail: 2, color);
            mesh.Tube(near, near + Vector3.Normalize(new Vector3(0.12f, 0, -1)) * Dango.Length, 0.014f, 0.014f, 4,
                Dango.StickColor);
        }
    }

    static void AddCup(MeshBuilder mesh, Vector3 at)
    {
        mesh.Tube(at, at + new Vector3(0, 0.17f, 0), 0.075f, 0.10f, 12, Hex(0x6F8F7C));
        mesh.Tube(at + new Vector3(0, 0.171f, 0), at + new Vector3(0, 0.175f, 0), 0.085f, 0.085f, 12, Hex(0x8DA53C));
    }

    static void AddFire(Stage stage, Vector3 at)
    {
        var clay = Hex(0x8A5A44);
        stage.Solid.Tube(at, at + new Vector3(0, 0.42f, 0), 0.40f, 0.48f, 14, clay);
        stage.Solid.At(at + new Vector3(0, 0.40f, 0), yawDegrees: 20, scale: 0.92f, () => TeaKettle.Add(stage.Solid));
        stage.Smoke.Add(new SmokeSource(at + new Vector3(0.05f, 1.05f, 0), Size: 0.36f, Drift: new(-0.25f, 0, 0)));
    }

    static void AddPerches(Vector3 at, List<Perch> perches)
    {
        // Four around the front of the umbrella.
        for (int i = 0; i < 4; i++)
        {
            float angle = MathF.Tau * (0.08f + 0.11f * i);
            var spot = at + new Vector3(0.95f, 3.75f, -0.85f)
                + OnCircle(angle, UmbrellaRadius * 0.62f, -0.198f * UmbrellaRadius);
            perches.Add(new Perch(spot, OnCircle(angle, 1)));
        }
    }
}
