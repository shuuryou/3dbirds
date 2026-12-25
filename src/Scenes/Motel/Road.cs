using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Motel;

/// <summary>
/// The desert floor, the road that crosses it without a single bend, and the car park. The road and its lines are flat
/// strips that lie a centimeter or two above the ground, one above the other.
/// </summary>
static class Road
{
    public const float HalfWidth = 3.1f;
    public const float FarEnd = -172;               // where it goes over the rise and is gone

    const float Tar = 0.015f;                       // how high the strips lie above the ground, in meters
    const float Paint = 0.021f;

    /// <summary>The marked places in front of the rooms: the X of the lines, and where they begin and end in
    /// Z.</summary>
    public static readonly float[] BayLines = [-16.6f, -11.7f, -6.8f];
    public const float BayBack = 4.2f;
    public const float BayFront = 9.8f;

    static readonly Vector3 Sand = Hex(0xB26A48);
    static readonly Vector3 PaleSand = Hex(0xCF9468);
    static readonly Vector3 Gravel = Hex(0x9A7566);
    static readonly Vector3 Asphalt = Hex(0x4A4248);
    static readonly Vector3 YellowLine = Hex(0xD9A23C);
    static readonly Vector3 WhiteLine = Hex(0xCFC4B4);

    /// <summary>All straight lines that run side by side seem to meet in one point; this one sits a little right of the
    /// middle.</summary>
    public static float CenterAt(float z) => 4.9f - 0.014f * z;

    public static void ShapeGround(Stage stage)
    {
        stage.Ground = (x, z) =>
        {
            float besideRoad = SmoothStep(HalfWidth + 1.5f, HalfWidth + 9, MathF.Abs(x - CenterAt(z)));
            float outsideYard = 1 - SmoothStep(-23.5f, -21, x) * SmoothStep(3, 1, x) * SmoothStep(-11, -8, z)
                * SmoothStep(15, 11, z);
            float bumps = Noise(x * 0.11f + 5, z * 0.13f) * 0.9f + Noise(x * 0.42f, z * 0.42f + 3) * 0.22f - 0.45f;
            // The plain dips a little and then climbs, so that we look at the road and not just along it.
            float plain = -0.7f * SmoothStep(-10, -60, z) + 9.0f * SmoothStep(-45, -200, z);
            return bumps * besideRoad * outsideYard + plain;
        };
        Terrain(stage);
        AddRoad(stage);
        AddCarPark(stage);
        // Now that the road lies there, whoever crosses it walks on the tar.
        var desert = stage.Ground;
        stage.Ground = (x, z) =>
        {
            bool isOnRoad = MathF.Abs(x - CenterAt(z)) < HalfWidth;
            return desert(x, z) + (isOnRoad ? LiftAt(z, Tar) : 0);
        };
        stage.Footprints = new Footprints(stage, Mix(Sand, PaleSand, 0.5f), lasts: 200, Sandiness);
    }

    /// <summary>1 in the open desert, 0 on the road and on the hard gravel of the yard.</summary>
    static float Sandiness(float x, float z)
    {
        float besideRoad = SmoothStep(HalfWidth, HalfWidth + 0.4f, MathF.Abs(x - CenterAt(z)));
        return besideRoad * (1 - Yard(x, z));
    }

    static float Yard(float x, float z) =>
        SmoothStep(-23, -20, x) * SmoothStep(3, 1, x) * SmoothStep(-10, -8, z) * SmoothStep(14, 11, z);

    static void Terrain(Stage stage) => Scenery.Terrain.Add(stage, (x, z, _) =>
    {
        var sand = Mix(Sand, PaleSand, 0.7f * Noise(x * 0.16f, z * 0.3f) + 0.3f * Noise(x * 1.3f, z * 1.3f));
        // Creosote bushes, too far away to be anything but dark dots.
        float bush = SmoothStep(0.66f, 0.80f, Noise(x * 0.55f + 20, z * 0.33f)) * SmoothStep(-18, -40, z);
        sand = Mix(sand, Hex(0x4E4A3A), bush * 0.7f);
        return Mix(sand, Gravel, Yard(x, z) * (0.6f + 0.4f * Noise(x * 1.1f, z * 1.1f)));
    });

    static void AddRoad(Stage stage)
    {
        AddStrip(stage, offset: 0, HalfWidth, Tar, (z, across) =>
        {
            // Sand blows over the edges, and where the wheels run the tar is polished darker.
            float edge = SmoothStep(0.80f, 1.0f, MathF.Abs(across) + 0.22f * Noise(z * 0.7f, across * 2 + 8) - 0.1f);
            float wheels = SmoothStep(0.16f, 0.04f, MathF.Abs(MathF.Abs(across) - 0.48f));
            var tar = Asphalt * (0.92f + 0.22f * Noise(z * 0.5f, across * 3) - 0.10f * wheels);
            return Mix(tar, Sand, edge);
        });
        AddStrip(stage, offset: -(HalfWidth - 0.35f), 0.06f, Paint, (_, _) => WhiteLine * 0.8f);
        AddStrip(stage, offset: HalfWidth - 0.35f, 0.06f, Paint, (_, _) => WhiteLine * 0.8f);
        const float dash = 2.4f;
        for (float z = 24; z > FarEnd; z -= dash * 2.4f)
            AddStrip(stage, offset: 0, 0.09f, Paint, (_, _) => YellowLine, from: z, to: z - dash);
    }

    /// <summary>
    /// What lies further away has to float a little higher: over a great distance the depth buffer can no longer tell
    /// two surfaces apart that nearly touch.
    /// </summary>
    /// <param name="lift">Meters above the ground, close to us.</param>
    static float LiftAt(float z, float lift) => lift * (1 + MathF.Max(0, 10 - z) * 0.08f);

    /// <summary>A strip along the road, cut into short pieces that follow the ground.</summary>
    static void AddStrip(Stage stage, float offset, float halfWidth, float lift, Func<float, float, Vector3> color,
        float from = 34, float to = FarEnd)
    {
        const int columns = 8;
        int acrossSteps = halfWidth > 1 ? columns : 1;

        Vector3 PointAt(float z, float across) => new(
            CenterAt(z) + offset + across * halfWidth,
            stage.Ground(CenterAt(z), z) + LiftAt(z, lift),
            z);

        void AddCorner(float z, float across) =>
            stage.Solid.Raw(PointAt(z, across), Vector3.UnitY, color(z, across), default);

        float z = from;
        while (z > to)
        {
            float next = MathF.Max(to, z - (1.2f + MathF.Max(0, 20 - z) * 0.03f));
            for (int column = 0; column < acrossSteps; column++)
            {
                float left = column * 2f / acrossSteps - 1;
                float right = (column + 1) * 2f / acrossSteps - 1;
                AddCorner(z, left);
                AddCorner(z, right);
                AddCorner(next, right);
                AddCorner(z, left);
                AddCorner(next, right);
                AddCorner(next, left);
            }
            z = next;
        }
    }

    static void AddCarPark(Stage stage)
    {
        var mesh = stage.Solid;
        const float level = 0.012f;
        const float tile = 1.0f;
        const float left = -19.6f;
        const float right = -0.8f;
        const float back = 2.0f;
        const float front = 11.0f;

        void AddCorner(float x, float z)
        {
            float fromEdge = MathF.Min(MathF.Min(x - left, right - x), MathF.Min(z - back, front - z));
            float worn = SmoothStep(1.4f, 0, fromEdge - 0.8f * Noise(x * 0.9f, z * 0.9f));
            var tar = Hex(0x574C50) * (0.88f + 0.26f * Noise(x * 0.8f + 9, z * 0.8f));
            mesh.Raw(new Vector3(x, level, z), Vector3.UnitY, Mix(tar, Gravel, worn), default);
        }

        for (float x = left; x < right - 0.01f; x += tile)
        {
            for (float z = back; z < front - 0.01f; z += tile)
            {
                AddCorner(x, z);
                AddCorner(x + tile, z);
                AddCorner(x + tile, z + tile);
                AddCorner(x, z);
                AddCorner(x + tile, z + tile);
                AddCorner(x, z + tile);
            }
        }
        foreach (float line in BayLines)
            mesh.Box(new(line, level - 0.004f, (BayBack + BayFront) / 2), new(0.13f, 0.02f, BayFront - BayBack),
                WhiteLine);
        // A concrete block at the head of every place, for those who brake late.
        for (int bay = 0; bay < BayLines.Length - 1; bay++)
            mesh.Box(new((BayLines[bay] + BayLines[bay + 1]) / 2, 0.12f, BayBack), new(2.2f, 0.2f, 0.25f),
                Hex(0xA79C90));
    }
}
