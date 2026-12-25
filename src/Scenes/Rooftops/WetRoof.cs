using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Rooftops;

/// <summary>
/// The stage: a flat roof of tarred felt, and no flat roof is flat. Wherever it sags the rain stays. The puddles are
/// not shapes at all: a single level sheet of water lies just under the whole roof, and shows where the roof dips
/// below it, exactly as in nature.
/// </summary>
static class WetRoof
{
    public const float BackEdge = -8;       // Z of the parapet
    const float HalfWidth = 30;
    const float FrontEdge = 20;             // behind the lower edge of the picture
    const float WaterLevel = -0.055f;       // meters; the roof itself is at 0
    const float DeepestHollow = 0.11f;

    static readonly Vector3 Felt = Hex(0x2E3338);
    static readonly Vector3 PaleFelt = Hex(0x43494F);
    static readonly Vector3 Stone = Hex(0x77716D);

    /// <summary>Where the roof sags: the middle, and how far it reaches across and in depth.</summary>
    static readonly (float X, float Z, float HalfWidth, float HalfDepth)[] Hollows =
    [
        (-0.6f, 8.6f, 5.4f, 1.9f), (-9.6f, 5.0f, 2.9f, 1.2f), (9.4f, 7.4f, 3.3f, 1.5f),
        (4.6f, 1.6f, 2.6f, 0.9f), (-4.6f, 0.6f, 2.0f, 0.7f), (5.0f, 13.2f, 2.4f, 0.8f), (-8.0f, 12.0f, 1.8f, 0.8f),
        (-0.8f, 14.0f, 2.6f, 0.55f), (11.8f, 3.6f, 2.2f, 0.6f), (-3.4f, 4.6f, 1.6f, 0.45f), (9.8f, 14.6f, 2.0f, 0.5f),
        (-14.4f, 6.6f, 2.0f, 0.8f),
    ];

    public static void Add(Stage stage)
    {
        // The street is a long way down, but the birds fly as if the roof went on for ever.
        stage.Ground = HeightAt;
        stage.Water = new Water(WaterLevel, Hex(0x1C252D), Chop: 0.10f, ReflectsWorld: true, Rain: 0.8f, Sheen: 0.42f,
            Area: (new Vector2(-HalfWidth, BackEdge), new Vector2(HalfWidth, FrontEdge)));
        LayFelt(stage);
        TarTheSeams(stage);
        BuildParapet(stage);
        LayDuckboards(stage);
    }

    static float HeightAt(float x, float z)
    {
        float ragged = (Noise(x * 0.9f, z * 0.9f) - 0.5f) * 0.55f + (Noise(x * 2.7f, z * 2.7f) - 0.5f) * 0.18f;
        float deepest = 0;
        foreach (var (middleX, middleZ, halfWidth, halfDepth) in Hollows)
        {
            var place = new Vector2((x - middleX) / halfWidth, (z - middleZ) / halfDepth);
            deepest = MathF.Max(deepest, SmoothStep(1.15f, 0.55f, place.Length() + ragged));
        }
        return -DeepestHollow * deepest;
    }

    static void LayFelt(Stage stage)
    {
        const int columns = 130;
        const int rows = 64;
        stage.Solid.AddSurface(columns, rows,
            (u, v) =>
            {
                float x = float.Lerp(-HalfWidth, HalfWidth, u);
                float z = float.Lerp(BackEdge, FrontEdge, v);
                return new Vector3(x, HeightAt(x, z), z);
            },
            (u, v, _) =>
            {
                float x = float.Lerp(-HalfWidth, HalfWidth, u);
                float z = float.Lerp(BackEdge, FrontEdge, v);
                float worn = 0.6f * Noise(x * 0.5f, z * 0.3f) + 0.4f * Noise(x * 2.1f, z * 2.1f);
                // Around a puddle the felt is dark: that is how far the water has been.
                float damp = SmoothStep(0, 0.05f, -HeightAt(x, z));
                return Mix(Felt, PaleFelt, worn) * (1 - 0.45f * damp);
            });
    }

    /// <summary>Roofing felt comes on rolls of a meter wide. Every joint is painted over with hot tar.</summary>
    static void TarTheSeams(Stage stage)
    {
        const float roll = 1.9f;
        const float piece = 0.8f;           // short pieces, so that the line follows the hollows
        const float above = 0.006f;
        var tar = Hex(0x1E2226);
        for (float x = -HalfWidth + 1; x < HalfWidth; x += roll)
        {
            for (float z = BackEdge; z < FrontEdge; z += piece)
            {
                float halfWidth = 0.022f + 0.016f * Noise(x * 3, z * 1.3f);
                Vector3 Point(float side, float along) =>
                    new(x + side * halfWidth, HeightAt(x, along) + above, along);
                stage.Solid.Quad(Point(-1, z), Point(1, z), Point(1, z + piece), Point(-1, z + piece), tar);
            }
        }
        for (int i = 0; i < 70; i++)        // where one roll ended and the next began
        {
            float left = -HalfWidth + 1 + stage.Rng.Next(31) * roll;
            float z = stage.Between(BackEdge, 15);
            float y = MathF.Min(HeightAt(left, z), HeightAt(left + roll, z)) + above;
            stage.Solid.Quad(new(left, y, z), new(left + roll, y, z), new(left + roll, y, z + 0.05f),
                new(left, y, z + 0.05f), tar);
        }
        for (int i = 0; i < 16; i++)        // patches from other years
        {
            float x = stage.Between(-15, 15);
            float z = stage.Between(-6, 14);
            if (HeightAt(x, z) < 0) continue;
            var half = new Vector2(stage.Between(0.4f, 0.9f), stage.Between(0.3f, 0.6f));
            var shade = Felt * stage.Between(0.65f, 1.25f);
            const float y = 0.010f;
            stage.Solid.Quad(new(x - half.X, y, z - half.Y), new(x + half.X, y, z - half.Y),
                new(x + half.X, y, z + half.Y), new(x - half.X, y, z + half.Y), shade);
        }
    }

    /// <summary>From the door to the pigeons, so that their owner gets there with dry feet.</summary>
    static void LayDuckboards(Stage stage)
    {
        const float back = -1.95f;
        const float front = -0.85f;
        const float slat = 0.24f;           // meters from one to the next
        var wood = Hex(0x7A6148);
        for (float x = -7.4f; x < 11.9f; x += slat)
        {
            float skew = stage.Between(-0.03f, 0.03f);
            stage.Solid.Box(new(x, 0.09f, (back + front) / 2 + skew), new(slat * 0.72f, 0.035f, front - back),
                wood.Jitter(stage.Rng, 0.22f));
        }
        foreach (float z in new[] { back + 0.15f, front - 0.15f })
            stage.Solid.Box(new(2.2f, 0.035f, z), new(19.4f, 0.07f, 0.09f), wood * 0.6f);
    }

    static void BuildParapet(Stage stage)
    {
        const float height = 0.95f;
        const float thick = 0.42f;
        Brickwork.AddBlock(stage, new(0, 0, BackEdge), new(HalfWidth * 2, height, thick), Brickwork.Red, sides: false);
        for (float x = -HalfWidth; x < HalfWidth; x += 1.5f)
        {
            stage.Solid.Box(new(x + 0.75f, height + 0.06f, BackEdge), new(1.47f, 0.13f, thick + 0.16f),
                Stone.Jitter(stage.Rng, 0.10f));
        }
    }
}
