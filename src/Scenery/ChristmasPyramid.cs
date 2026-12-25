using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A Christmas pyramid from the Ore Mountains, in the size that fits on a market square. Warm air rises from the
/// candles, pushes against the slanting blades on top, and turns the axle with everything on it. The first turbine that
/// many a German child ever sees.
/// </summary>
public static class ChristmasPyramid
{
    const int Corners = 8;
    const int Blades = 12;

    /// <summary>The floors from below: (height of the floor, radius), in meters.</summary>
    static readonly (float Floor, float Radius)[] Tiers = [(1.2f, 1.75f), (3.0f, 1.30f), (4.5f, 0.88f)];
    const float HubHeight = 5.95f;

    static readonly Vector3 Wood = Hex(0xA0683A);
    static readonly Vector3 DarkWood = Hex(0x6A3C22);
    static readonly Vector3 Wax = Hex(0xC8303A);
    static readonly Vector3 Flame = Hex(0xFFB850);

    public static void Add(Stage stage, Vector3 at)
    {
        stage.Solid.At(Matrix4x4.CreateTranslation(at), () => AddFrame(stage.Solid));
        // Every tier turns a little slower than the one below, and the blades fastest of all. That is not how one axle
        // works, but it is how one remembers it.
        for (int tier = 0; tier < Tiers.Length; tier++)
        {
            var (floor, radius) = Tiers[tier];
            var figures = BuildFigures(tier, radius * 0.66f);
            Turn(stage, figures, at + new Vector3(0, floor + 0.08f, 0), speed: 0.55f - 0.08f * tier);
        }
        Turn(stage, BuildBlades(), at + new Vector3(0, HubHeight, 0), 0.75f);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 3.2f, 0), new(2.2f, 3.9f, 2.2f)));
    }

    static void Turn(Stage stage, MeshBuilder mesh, Vector3 at, float speed) =>
        stage.Props.Add(new Prop(mesh, time => Matrix4x4.CreateRotationY(time * speed)
            * Matrix4x4.CreateTranslation(at)));

    static void AddFrame(MeshBuilder mesh)
    {
        mesh.Glow = 0.12f;
        mesh.Tube(new(0, -0.2f, 0), new(0, 1.2f, 0), 1.75f, 1.55f, Corners, DarkWood);
        for (int tier = 0; tier < Tiers.Length; tier++)
        {
            var (floor, radius) = Tiers[tier];
            bool isTop = tier == Tiers.Length - 1;
            float above = isTop ? HubHeight - 0.25f : Tiers[tier + 1].Floor;
            float roofRadius = isTop ? 0.25f : Tiers[tier + 1].Radius;
            mesh.Glow = 0.30f;
            mesh.Tube(new(0, floor - 0.06f, 0), new(0, floor + 0.08f, 0), radius, radius, Corners, Wood);
            for (int corner = 0; corner < Corners; corner++)
            {
                float angle = (corner + 0.5f) * MathF.Tau / Corners;
                mesh.Glow = 0.18f;
                mesh.Tube(OnCircle(angle, radius * 0.88f, floor), OnCircle(angle, roofRadius * 0.92f, above), 0.045f,
                    0.045f, 4, DarkWood, caps: false);
                AddCandle(mesh, OnCircle(angle, radius * 1.04f, floor + 0.08f), 0.44f - 0.06f * tier);
            }
        }
        mesh.Glow = 0;
    }

    static void AddCandle(MeshBuilder mesh, Vector3 foot, float height)
    {
        var wick = foot + new Vector3(0, height, 0);
        mesh.Glow = 0.35f;
        mesh.Tube(foot, wick, 0.055f, 0.050f, 6, Wax);
        mesh.Glow = 2.6f;
        mesh.Tube(wick, wick + new Vector3(0, 0.06f, 0), 0.02f, 0.05f, 5, Flame, caps: false);
        mesh.Tube(wick + new Vector3(0, 0.06f, 0), wick + new Vector3(0, 0.22f, 0), 0.05f, 0, 5, Flame, caps: false);
        mesh.Glow = 0;
    }

    /// <summary>Little turned people and trees in single file, each made of a skirt, a ball and a hat.</summary>
    static MeshBuilder BuildFigures(int tier, float radius)
    {
        Vector3[] coats = [Hex(0x2C5E94), Hex(0xB8303A), Hex(0xE8DCC4), Hex(0x2F6A42)];
        var mesh = new MeshBuilder { Glow = 0.45f };
        int figures = 7 - tier;
        for (int i = 0; i < figures; i++)
        {
            var foot = OnCircle(i * MathF.Tau / figures, radius);
            Vector3 Up(float y) => foot + new Vector3(0, y, 0);
            if (i % 3 == 2)
            {
                mesh.Tube(Up(0.10f), Up(0.85f), 0.24f, 0, 7, Hex(0x3C7A4A));
                continue;
            }
            mesh.Tube(Up(0), Up(0.58f), 0.17f, 0.09f, 8, coats[(i + tier) % coats.Length]);
            mesh.Ball(Up(0.68f), new(0.105f), detail: 1, Hex(0xF0C8A0));
            mesh.Tube(Up(0.74f), Up(0.96f), 0.10f, 0.07f, 7, coats[(i + tier + 1) % coats.Length]);
        }
        return mesh;
    }

    /// <summary>Paddles around a hub, each turned a little about its own length, so that the air has to push it aside.
    /// </summary>
    static MeshBuilder BuildBlades()
    {
        const float length = 1.95f;
        const float slant = 0.55f;          // radians
        var mesh = new MeshBuilder { Glow = 0.42f };
        mesh.Tube(new(0, -0.22f, 0), new(0, 0.16f, 0), 0.20f, 0.16f, 10, DarkWood);
        mesh.Ball(new(0, 0.22f, 0), new(0.13f), detail: 1, Hex(0xE0A83C));
        for (int i = 0; i < Blades; i++)
        {
            var blade = Matrix4x4.CreateRotationX(slant) * Matrix4x4.CreateRotationY(i * MathF.Tau / Blades);
            mesh.At(blade, () =>
            {
                mesh.Box(new(0.42f, 0, 0), new(0.6f, 0.045f, 0.07f), DarkWood);
                mesh.Box(new(length * 0.67f, 0, 0), new(length * 0.68f, 0.03f, 0.40f), Wood * 1.1f);
            });
        }
        return mesh;
    }
}
