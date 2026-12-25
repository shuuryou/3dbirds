using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Faroes;

/// <summary>
/// The land on the left: a grassy table that ends at a cliff. One line on the map, the edge, decides everything: how
/// high the ground is, where the columns of the cliff stand, and where the waves break.
/// </summary>
static class Coast
{
    public const float SeaLevel = -9;
    public const float SeaBed = -13;
    public const float PathZ = 18.2f;

    /// <summary>The front door of the puffin that nobody can miss, beside the path.</summary>
    public static readonly Vector2 KnollDoor = new(-7.3f, 16.6f);

    // How far to the right (X) the land reaches, every six meters from Z = 24, in front, to Z = -66. The dent in the
    // middle is a cove, and its far wall faces us; the bulge behind it is the cape with the lighthouse.
    const float FirstZ = 24;
    const float StepZ = 6;
    static readonly float[] Edge =
        [11, 4.6f, 1.0f, -1.6f, -4.8f, -9.0f, -11.8f, -12.4f, -10, -4, 3.5f, 6.5f, 5, -3, -18, -60];

    public static float EdgeAt(float z)
    {
        float place = Math.Clamp((FirstZ - z) / StepZ, 0, Edge.Length - 1.001f);
        int index = (int)place;
        float smooth = float.Lerp(Edge[index], Edge[index + 1], SmoothStep(0, 1, place - index));
        return smooth + 1.1f * (Noise(z * 0.45f, 3) - 0.5f);
    }

    /// <summary>Meters from the edge: above zero on land, below zero out at sea.</summary>
    public static float Inland(float x, float z)
    {
        return (EdgeAt(z) - x) / PerMeterInland(z);
    }

    /// <summary>
    /// Meters to the left for every meter inland. Where the edge runs at a slant, the way to it is shorter than the way
    /// straight to the right.
    /// </summary>
    static float PerMeterInland(float z)
    {
        float slant = EdgeAt(z + 0.5f) - EdgeAt(z - 0.5f);
        return MathF.Sqrt(1 + slant * slant);
    }

    /// <summary>The grass, as if there were no cliff.</summary>
    public static float Meadow(float x, float z)
    {
        float bumps = 0.5f * (Noise(x * 0.32f, z * 0.32f) - 0.5f) + 0.16f * Noise(x * 1.1f, z * 1.1f);
        // The path along the foot of the bank, which generations of sheep have trodden flat.
        bumps *= 1 - 0.85f * SmoothStep(2.8f, 1.3f, MathF.Abs(z - PathZ));
        // The bank with the front doors of the puffins.
        float bank = 1.7f * SmoothStep(5.6f, 3.0f, z) * SmoothStep(-3.6f, -7.5f, x);
        // A knoll beside the path, for one more door. It rises just behind the burrow, which brings a bank of its own.
        var toKnoll = new Vector2((x - KnollDoor.X) / 2.4f, (z - KnollDoor.Y + 2.6f) / 1.5f);
        float knoll = 0.75f * SmoothStep(1, 0.35f, toKnoll.Length());
        float hill = 1.6f * SmoothStep(-13, -27, x);
        float back = 4.2f * SmoothStep(-10, -44, z);
        return bumps + bank + knoll + hill + back;
    }

    /// <summary>Falls away steeply just behind the columns, which hide the slope.</summary>
    public static float Ground(float x, float z) =>
        float.Lerp(SeaBed, Meadow(x, z), SmoothStep(-1.3f, 0.25f, Inland(x, z)));

    /// <summary>The same, but rising toward the edge from seven meters out at sea.</summary>
    public static float GroundWithRamp(float x, float z)
    {
        const float steepness = 1.1f;
        float ramp = Meadow(x, z) + MathF.Min(Inland(x, z), 0) * steepness;
        return MathF.Max(Ground(x, z), ramp);
    }

    /// <summary>
    /// The turf along the edge. The tiles of the terrain are up to two meters long, far too coarse for a sharp edge,
    /// so the last strip of the meadow is a mesh of its own just above it. It ends in a cut of dark soil over the
    /// columns.
    /// </summary>
    /// <param name="color">Of the meadow at (x, z).</param>
    public static void LayEdge(Stage stage, Func<float, float, Vector3> color)
    {
        const float firstZ = 23;
        const float lastZ = -64;
        // From the meadow to the edge: meters inland, and meters below the grass where it is cut.
        (float Inland, float Below)[] profile =
        [
            (3.2f, 0.10f), (2.7f, 0), (2.2f, 0), (1.7f, 0), (1.2f, 0), (0.7f, 0), (0.3f, 0), (0.05f, 0.03f),
            (0, 0.12f), (0.1f, 0.42f),
        ];
        int rows = profile.Length - 1;

        Vector3 Point(float u, float v)
        {
            float z = float.Lerp(firstZ, lastZ, u);
            float place = Math.Clamp(v, 0, 0.9999f) * rows;
            var (from, to) = (profile[(int)place], profile[(int)place + 1]);
            float inland = float.Lerp(from.Inland, to.Inland, place % 1);
            float below = float.Lerp(from.Below, to.Below, place % 1);
            // The longer the tiles, the further they stray from the true height of the meadow.
            float lift = float.Lerp(0.03f, 0.18f, SmoothStep(5, -40, z));
            // At the back, where they are longest, the strip must be wider to cover the last of them.
            float wider = float.Lerp(1, 2.5f, SmoothStep(-38, -48, z));
            float x = EdgeAt(z) - inland * wider * PerMeterInland(z);
            return new Vector3(x, Meadow(x, z) + lift - below, z);
        }

        var soil = Hex(0x3A2C22);
        stage.Solid.AddSurface(columns: 260, rows, Point, (u, v, _) =>
        {
            var place = Point(u, v);
            return v * rows > rows - 1.5f ? soil : color(place.X, place.Z);
        });
    }

    static float? ColumnTop(float x, float z)
    {
        float inland = Inland(x, z);
        if (inland > 0.9f || inland < -3.4f) return null;
        float chance = Noise(x * 9.7f, z * 9.7f);
        float meadow = Meadow(x, z);
        if (inland > 0) return meadow - 0.15f - 0.25f * chance;
        if (inland > -1.5f) return meadow - 0.5f + inland * 1.6f - 2.2f * chance * chance;
        // In front of the wall, what is left of columns that fell long ago.
        return chance > 0.35f ? SeaLevel - 1 + 5.5f * chance * chance * SmoothStep(-3.6f, -1.2f, inland) : null;
    }

    public static void RaiseCliffs(Stage stage)
    {
        var columns = new BasaltColumns(spacing: 0.95f, ColumnTop, SeaLevel - 1.5f)
        {
            WetBelow = SeaLevel + 1.6f,
            Whitened = 0.35f,
        };
        columns.AddTo(stage, minX: -22, maxX: 22, minZ: -58, maxZ: 22);

        var shore = new List<Vector2>();
        for (float z = 14; z > -60; z -= 1.2f)
            shore.Add(new Vector2(EdgeAt(z) + 2.6f, z));
        Surf.Add(stage, shore, SeaLevel, spray: 15, isClosed: false, seaIsLeft: false);
    }
}
