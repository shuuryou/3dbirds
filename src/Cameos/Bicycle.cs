using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// A red town bicycle with a basket, in meters, facing +Z, with the ground at height 0. The wheel is a separate mesh
/// around its own hub, because it turns; cranks and pedals move too and are drawn by the rider.
/// </summary>
static class Bicycle
{
    public const float WheelRadius = 0.36f;
    public const float CrankLength = 0.17f;

    public static readonly Vector3 RearHub = new(0, WheelRadius, -0.52f);
    public static readonly Vector3 FrontHub = new(0, WheelRadius, 0.62f);
    public static readonly Vector3 PedalAxle = new(0, 0.33f, -0.04f);

    /// <summary>The right-hand end of the handlebars; the left is its mirror image.</summary>
    public static readonly Vector3 Grip = new(0.27f, 1.16f, 0.24f);

    static readonly Vector3 Saddle = new(0, 0.98f, -0.27f);
    static readonly Vector3 HeadTubeBottom = new(0, 0.70f, 0.40f);
    static readonly Vector3 HeadTubeTop = new(0, 1.02f, 0.33f);

    static readonly Vector3 Red = Hex(0xC8322E);
    static readonly Vector3 Metal = Hex(0xBFC2C8);
    static readonly Vector3 Leather = Hex(0x6B4226);
    static readonly Vector3 Cane = Hex(0xB98A52);

    // ---- Frame --------------------------------------------------------------------------------------------

    public static MeshBuilder BuildFrame()
    {
        var mesh = new MeshBuilder();
        AddMainTubes(mesh);
        AddForks(mesh, x: -0.06f);
        AddForks(mesh, x: 0.06f);
        AddChain(mesh);
        AddSaddle(mesh);
        AddHandlebars(mesh);
        AddMudguard(mesh, RearHub, startAngle: -1.25f - 0.35f);
        AddMudguard(mesh, FrontHub, startAngle: -1.25f + 0.25f);
        var basket = HeadTubeTop + new Vector3(0, -0.02f, 0.27f);
        AddBasket(mesh, basket);
        AddFish(mesh, basket + new Vector3(0.02f, 0.10f, 0.02f));
        return mesh;
    }

    static void AddBar(MeshBuilder mesh, Vector3 start, Vector3 end, float radius, Vector3 color) =>
        mesh.Tube(start, end, radius, radius, 7, color);

    /// <summary>A point on the seat tube: 0 at the pedals, 1 at the saddle.</summary>
    static Vector3 OnSeatTube(float share) => Vector3.Lerp(PedalAxle, Saddle, share);

    static void AddMainTubes(MeshBuilder mesh)
    {
        var headTube = HeadTubeTop - HeadTubeBottom;
        AddBar(mesh, PedalAxle, OnSeatTube(0.86f), 0.024f, Red);
        AddBar(mesh, PedalAxle, HeadTubeBottom, 0.026f, Red);
        AddBar(mesh, OnSeatTube(0.80f), Vector3.Lerp(HeadTubeBottom, HeadTubeTop, 0.75f), 0.023f, Red);
        AddBar(mesh, HeadTubeBottom - headTube * 0.1f, HeadTubeTop, 0.030f, Red);
        AddBar(mesh, OnSeatTube(0.86f), Saddle, 0.016f, Metal);
    }

    /// <summary>The thin tubes on one side of both wheels.</summary>
    static void AddForks(MeshBuilder mesh, float x)
    {
        var aside = new Vector3(x, 0, 0);
        AddBar(mesh, RearHub + aside, PedalAxle + aside * 0.5f, 0.014f, Red);
        AddBar(mesh, RearHub + aside, OnSeatTube(0.78f), 0.013f, Red);

        var shoulder = HeadTubeBottom + new Vector3(x, -0.04f, 0.02f);
        AddBar(mesh, HeadTubeBottom, shoulder, 0.016f, Red);
        AddBar(mesh, shoulder, FrontHub + aside, 0.015f, Red);
    }

    static void AddChain(MeshBuilder mesh)
    {
        const float x = 0.055f;
        var black = Hex(0x232325);
        mesh.Tube(PedalAxle + new Vector3(0.05f, 0, 0), PedalAxle + new Vector3(0.06f, 0, 0), 0.09f, 0.09f, 14, Metal);
        AddBar(mesh, PedalAxle + new Vector3(x, 0.088f, 0), RearHub + new Vector3(x, 0.045f, 0), 0.007f, black);
        AddBar(mesh, PedalAxle + new Vector3(x, -0.088f, 0), RearHub + new Vector3(x, -0.045f, 0), 0.007f, black);
    }

    static void AddSaddle(MeshBuilder mesh) =>
        mesh.Blob(Saddle + new Vector3(0, 0.03f, -0.03f), new(0.11f, 0.045f, 0.17f), detail: 1, lumpiness: 0,
            seed: 1, _ => Leather);

    static void AddHandlebars(MeshBuilder mesh)
    {
        var stem = HeadTubeTop + new Vector3(0, 0.12f, -0.02f);
        AddBar(mesh, HeadTubeTop, stem, 0.015f, Metal);
        foreach (int side in new[] { -1, 1 })
        {
            var bend = stem + new Vector3(side * 0.18f, 0.04f, 0.05f);
            var grip = new Vector3(side * Grip.X, Grip.Y, Grip.Z);
            AddBar(mesh, stem, bend, 0.013f, Metal);
            AddBar(mesh, bend, grip, 0.013f, Metal);
            AddBar(mesh, grip, grip + new Vector3(0, -0.01f, -0.10f), 0.021f, Leather);
        }
        var bell = stem + new Vector3(0.10f, 0.06f, 0.03f);
        mesh.Blob(bell, new(0.035f, 0.03f, 0.035f), detail: 1, lumpiness: 0, seed: 1, _ => Metal);
    }

    /// <summary>A curved strip just outside the tire. Angles in radians; 0 is straight up.</summary>
    static void AddMudguard(MeshBuilder mesh, Vector3 hub, float startAngle)
    {
        Vector3 PointAt(int step)
        {
            float angle = startAngle + step * 0.26f;
            return hub + new Vector3(0, MathF.Cos(angle), MathF.Sin(angle)) * (WheelRadius + 0.045f);
        }

        var halfWidth = new Vector3(0.035f, 0, 0);
        for (int i = 0; i < 9; i++)
        {
            var from = PointAt(i);
            var to = PointAt(i + 1);
            mesh.Quad(from - halfWidth, from + halfWidth, to + halfWidth, to - halfWidth, Red);
        }
    }

    /// <summary>Woven from four hoops and twelve uprights, a little wider at the top.</summary>
    static void AddBasket(MeshBuilder mesh, Vector3 center)
    {
        const int uprights = 12;
        const float bottom = -0.12f;
        const float bottomWidth = 0.82f;
        const float top = 0.12f;
        const float topWidth = 1.03f;
        (float Y, float Width)[] hoops = [(bottom, bottomWidth), (-0.04f, 0.90f), (0.04f, 0.96f), (top, topWidth)];

        Vector3 Rim(int step, float y, float width)
        {
            float angle = step * MathF.Tau / uprights;
            return center + new Vector3(MathF.Cos(angle) * 0.20f * width, y, MathF.Sin(angle) * 0.15f * width);
        }

        for (int i = 0; i < uprights; i++)
        {
            foreach (var (y, width) in hoops)
                AddBar(mesh, Rim(i, y, width), Rim(i + 1, y, width), 0.013f, Cane);
            AddBar(mesh, Rim(i, bottom, bottomWidth), Rim(i, top, topWidth), 0.010f, Cane * 0.85f);
            mesh.Tri(center + new Vector3(0, bottom, 0), Rim(i, bottom, bottomWidth), Rim(i + 1, bottom, bottomWidth),
                Cane * 0.7f);
        }
    }

    /// <summary>The day's shopping: one fish, tail up.</summary>
    static void AddFish(MeshBuilder mesh, Vector3 at)
    {
        var fin = Hex(0x587C98);
        mesh.At(Matrix4x4.CreateRotationX(-1.05f) * Matrix4x4.CreateTranslation(at), () =>
        {
            mesh.Blob(default, new(0.045f, 0.065f, 0.21f), detail: 1, lumpiness: 0, seed: 3,
                direction => direction.Y < -0.2f ? Hex(0xE8EEF2) : Hex(0x6F93AE));
            mesh.Tri(new(0, 0, 0.18f), new(0, 0.09f, 0.31f), new(0, 0.0f, 0.25f), fin);
            mesh.Tri(new(0, 0, 0.18f), new(0, -0.09f, 0.31f), new(0, 0.0f, 0.25f), fin);
        });
    }

    // ---- Wheel --------------------------------------------------------------------------------------------

    /// <summary>Tire, spokes and hub around the origin, turning about X.</summary>
    public static MeshBuilder BuildWheel()
    {
        var mesh = new MeshBuilder();
        AddTire(mesh);
        AddSpokes(mesh);
        mesh.Tube(new(-0.06f, 0, 0), new(0.06f, 0, 0), 0.026f, 0.026f, 8, Metal);
        return mesh;
    }

    /// <summary>A torus: a small circle (the tube) swept along a large one (the wheel).</summary>
    static void AddTire(MeshBuilder mesh)
    {
        const int aroundWheel = 28;
        const int aroundTube = 6;
        const float tubeRadius = 0.024f;

        Vector3 Surface(int step, int side)
        {
            float wheelAngle = step * MathF.Tau / aroundWheel;
            float tubeAngle = side * MathF.Tau / aroundTube;
            float distance = WheelRadius - tubeRadius + MathF.Cos(tubeAngle) * tubeRadius;
            return new Vector3(
                MathF.Sin(tubeAngle) * tubeRadius,
                MathF.Cos(wheelAngle) * distance,
                MathF.Sin(wheelAngle) * distance);
        }

        for (int step = 0; step < aroundWheel; step++)
        {
            for (int side = 0; side < aroundTube; side++)
            {
                bool isWhiteWall = side is 1 or 4;
                mesh.Quad(Surface(step, side), Surface(step + 1, side), Surface(step + 1, side + 1),
                    Surface(step, side + 1), isWhiteWall ? Hex(0xD8CDB4) : Hex(0x26262A));
            }
        }
    }

    static void AddSpokes(MeshBuilder mesh)
    {
        const int spokes = 14;
        const float rim = WheelRadius - 0.04f;
        for (int i = 0; i < spokes; i++)
        {
            float angle = i * MathF.Tau / spokes;
            int side = i % 2 * 2 - 1;       // from the left and the right end of the hub in turn
            mesh.Tube(new(side * 0.03f, 0, 0), new(0, MathF.Cos(angle) * rim, MathF.Sin(angle) * rim),
                0.0045f, 0.0045f, 3, Hex(0xD0D3D8), caps: false);
        }
    }
}
