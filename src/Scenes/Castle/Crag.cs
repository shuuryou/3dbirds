using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Castle;

/// <summary>
/// The shape of the land: a courtyard on top of a rock, and the valley far below it. We look over the edge, so
/// everything between the courtyard and the river is hidden, and that gap is what makes it feel high.
/// </summary>
static class Crag
{
    /// <summary>Meters. The courtyard is at 0.</summary>
    public const float River = -17.5f;
    const float ValleyFloor = -16.6f;

    static readonly Vector3 Grass = Hex(0x3E5244);
    static readonly Vector3 PaleGrass = Hex(0x6E8472);
    static readonly Vector3 Path = Hex(0x92948E);
    static readonly Vector3 RockColor = Hex(0x5C626C);
    static readonly Vector3 Meadow = Hex(0x506A60);
    static readonly Vector3 Woods = Hex(0x2C4240);

    /// <summary>Where the river runs: its Z at a given X. A wide bend that shines on both sides of the
    /// village.</summary>
    public static float RiverAt(float x) => -112 - 13 * MathF.Sin(x * 0.030f + 0.5f) - 0.0012f * x * x;

    public static float GroundAt(float x, float z)
    {
        // The rim of the rock wanders in and out, and it sags in the middle, where the wall has gone down with it.
        float rim = -8.5f + 3 * (Noise(x * 0.16f + 7, 2) - 0.5f) - 0.10f * MathF.Max(MathF.Abs(x) - 8, 0);
        float sag = 0.9f * SmoothStep(8, 2, MathF.Abs(x - 1)) * SmoothStep(-1, -8, z);
        float bumps = 0.34f * (Noise(x * 0.22f + 3, z * 0.22f) - 0.5f) + 0.12f * (Noise(x * 0.9f, z * 0.9f) - 0.5f);
        float mound = 1.0f * SmoothStep(9, 3, Vector2.Distance(new(x, z), new(-14.5f, -4)));
        float courtyard = bumps + mound - sag;

        float cliff = SmoothStep(rim, rim - 13, z);
        return float.Lerp(courtyard, ValleyAt(x, z), cliff);
    }

    static float ValleyAt(float x, float z)
    {
        float toRiver = MathF.Abs(z - RiverAt(x));
        float bed = 1.6f * SmoothStep(13, 8, toRiver);
        // The slopes on both sides leave a gap in the middle, and that is where the moon hangs.
        float fromMiddle = MathF.Abs(x + 6 + (z + 100) * 0.12f);
        float slopes = 34 * SmoothStep(34, 150, fromMiddle) * SmoothStep(-40, -110, z);
        float behind = 14.5f * SmoothStep(-138, -178, z);
        float roll = 2.2f * Noise(x * 0.03f, z * 0.03f);
        return ValleyFloor + slopes + behind + roll * SmoothStep(14, 30, toRiver) - bed;
    }

    public static void LayGround(Stage stage) =>
        Terrain.Add(stage, (x, z, normal) => ColorAt(x, z, normal));

    static Vector3 ColorAt(float x, float z, Vector3 normal)
    {
        if (z < -40)
        {
            float field = Noise(MathF.Floor(x / 17 + z * 0.02f) * 3.7f, MathF.Floor(z / 13) * 5.3f);
            var land = Mix(Meadow, PaleGrass, field * 0.6f);
            return Mix(land, Woods, SmoothStep(3, 9, GroundAt(x, z) - ValleyFloor));
        }
        float patches = 0.65f * Noise(x * 0.4f, z * 0.4f) + 0.35f * Noise(x * 1.8f, z * 1.8f);
        var grass = Mix(Grass, PaleGrass, patches);
        float worn = SmoothStep(1.5f, 0.5f, MathF.Abs(x - PathAt(z))) * SmoothStep(-7, -4, z);
        grass = Mix(grass, Path, worn * (0.45f + 0.55f * Noise(x * 1.4f, z * 1.4f)));
        return Mix(RockColor, grass, SmoothStep(0.72f, 0.88f, normal.Y));
    }

    /// <summary>The path from the gate to the chapel: its X at a given Z.</summary>
    public static float PathAt(float z) => -6.8f + 9 * SmoothStep(-6, 10, z);

    /// <summary>Loose rock along the rim, and stones that fell from the walls and stayed where they were.</summary>
    public static void ScatterStones(Stage stage)
    {
        for (int i = 0; i < 16; i++)
        {
            float x = -9 + i * 1.2f + stage.Between(-0.4f, 0.4f);
            var spot = stage.OnGround(x, stage.Between(-9.2f, -7.4f));
            var size = new Vector3(stage.Between(0.5f, 1.1f), stage.Between(0.3f, 0.6f), stage.Between(0.4f, 0.8f));
            stage.Solid.Blob(spot, size, 2, lumpiness: 0.16f, stage.Rng.Next(), direction =>
                Mix(RockColor, PaleGrass, 0.5f * SmoothStep(0.5f, 0.9f, direction.Y)).Jitter(stage.Rng, 0.10f));
        }
        for (int i = 0; i < 46; i++)
        {
            bool isLeft = i % 2 == 0;
            float x = isLeft ? stage.Between(-12, -3) : stage.Between(6, 20);
            var spot = stage.OnGround(x, stage.Between(-3.5f, 1.5f));
            var turn = Matrix4x4.CreateFromYawPitchRoll(stage.Between(0, 6), stage.Between(-0.4f, 0.4f),
                stage.Between(-0.3f, 0.3f)) * Matrix4x4.CreateTranslation(spot);
            var size = new Vector3(stage.Between(0.35f, 0.9f), 0.36f, stage.Between(0.35f, 0.6f));
            stage.Solid.At(turn, () => stage.Solid.Box(Vector3.Zero, size, Hex(0x7C828E).Jitter(stage.Rng, 0.18f)));
        }
    }
}
