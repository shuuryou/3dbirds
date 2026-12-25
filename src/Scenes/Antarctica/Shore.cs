using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Antarctica;

/// <summary>
/// The two pieces of land: a headland of black rock on the left with a hut on it, and the snow bank in front on which
/// the penguins live, and we stand.
/// </summary>
static class Shore
{
    const float SeaBed = -3.5f;
    const float BankHeight = 1.15f;

    static readonly Vector3 Snow = Hex(0xE6ECF6);
    static readonly Vector3 SoftSnow = Hex(0xD6E0F0);
    static readonly Vector3 Rock = Hex(0x43454D);
    static readonly Vector3 BrownRock = Hex(0x5A524C);

    public static readonly SnowRamp Ramp = new(Foot: new(-7.6f, BankHeight + 0.05f, 17.2f),
        Lip: new(-3.2f, 3.1f, 17.2f), Width: 1.1f);

    public static readonly Vector2 Hut = new(-15.6f, -6.5f);
    const float HutFloor = 2.9f;
    static readonly Vector2 HutDoor = new(-17.1f, -5.1f);
    static readonly Vector2 PathEnd = new(-15.3f, -0.3f);

    /// <summary>Where the penguins stand about, as (x, z).</summary>
    public static readonly Vector2[] Colony =
        [new(-5.4f, 21.2f), new(-7.6f, 20.7f), new(-6.7f, 22.2f), new(-4.3f, 20.4f), new(-3.7f, 21.9f)];

    // ---- The lie of the land ------------------------------------------------------------------------------

    /// <summary>Meters from the edge of the snow bank; above zero is on it.</summary>
    static float OnBank(float x, float z)
    {
        float ragged = 1.3f * (Noise(x * 0.45f + 3, z * 0.45f) - 0.5f);
        float left = MathF.Min(-2.6f - x, z - 9.4f);
        // A small bay comes close to us, and only the old boat lies further out.
        float inFront = z - float.Lerp(21.5f, 19.4f, SmoothStep(2.2f, 5.5f, x));
        return Sculpture.SoftMax(left, inFront, 2.5f) + ragged;
    }

    /// <summary>The same for the headland.</summary>
    static float OnHeadland(float x, float z)
    {
        float ragged = 3.2f * (Noise(x * 0.28f + 40, z * 0.28f) - 0.5f) + 1.2f * (Noise(x * 0.8f, z * 0.8f) - 0.5f);
        float front = MathF.Min(-7.6f - x, 5.4f - z);
        return MathF.Min(front, z + 22) + ragged;
    }

    public static float Ground(float x, float z)
    {
        float bank = OnBank(x, z);
        float bankTop = BankHeight + 0.25f * (Noise(x * 0.4f, z * 0.5f + 9) - 0.5f) + 0.10f * MathF.Max(z - 19, 0);
        float low = float.Lerp(SeaBed, bankTop, SmoothStep(-0.7f, 0.45f, bank));

        float headland = OnHeadland(x, z);
        float steps = 1.5f * SmoothStep(-0.8f, 0.6f, headland) + 1.3f * SmoothStep(2.2f, 3.4f, headland)
            + 1.4f * SmoothStep(5.2f, 8, headland) + 2.5f * SmoothStep(9, 22, headland);
        float bumps = 0.9f * (Noise(x * 0.55f + 11, z * 0.55f) - 0.5f) + 0.4f * (Noise(x * 1.5f, z * 1.5f) - 0.5f);
        float high = SeaBed + (steps - SeaBed + bumps) * SmoothStep(-1.2f, 0, headland);
        // Somebody has leveled the ground before building the hut, and keeps the way to the door clear.
        var spot = new Vector2(x, z);
        float toYard = MathF.Min(Vector2.Distance(spot, Hut), DistanceToPath(spot) + 1.8f);
        float yard = SmoothStep(4.6f, 3.0f, toYard);
        return float.Lerp(MathF.Max(low, high), HutFloor, yard);
    }

    /// <summary>In meters, from the line between the door of the hut and the end of the path.</summary>
    static float DistanceToPath(Vector2 spot)
    {
        var path = PathEnd - HutDoor;
        // How far along the path we are when we stand closest to the spot: 0 at the door, 1 at the end.
        float along = Math.Clamp(Vector2.Dot(spot - HutDoor, path) / path.LengthSquared(), 0, 1);
        return Vector2.Distance(spot, HutDoor + path * along);
    }

    /// <summary>How much snow there is to step into: 0 on the rock that the sea keeps bare.</summary>
    public static float SnowDepth(float x, float z) => SmoothStep(0.35f, 0.75f, Ground(x, z));

    public static Vector3 GroundColor(float x, float z)
    {
        var snow = Mix(SoftSnow, Snow, Noise(x * 0.5f, z * 0.7f));
        if (OnHeadland(x, z) < -1.5f) return snow;

        // The sea keeps the lowest part bare.
        float bare = SmoothStep(0.55f, 0.15f, Ground(x, z));
        var rock = Mix(Rock, BrownRock, 0.7f * Noise(x * 0.9f, z * 0.9f + 20));
        return Mix(snow, rock, bare);
    }

    // ---- What lies on it ----------------------------------------------------------------------------------

    /// <summary>Crags on the headland, where the petrels sit: white birds on black rock.</summary>
    public static void RaiseCrags(Stage stage)
    {
        (float X, float Z, Vector3 Size, float Snow, int Birds)[] crags =
        [
            (-10.2f, 2.4f, new(2.7f, 1.7f, 2.0f), 0.46f, 10), (-15.0f, 3.6f, new(2.8f, 1.3f, 1.8f), 0.48f, 8),
            (-9.6f, -4.4f, new(2.6f, 2.5f, 2.6f), 0.50f, 9), (-20.6f, 1.2f, new(2.8f, 2.2f, 2.2f), 0.48f, 6),
            (-10.2f, -12.5f, new(3.2f, 3.0f, 3.0f), 0.50f, 0),
        ];
        var solids = new List<Func<Vector3, float>>();
        foreach (var (x, z, size, snow, birds) in crags)
        {
            var color = Rock.Jitter(stage.Rng, 0.1f);
            solids.Add(Outcrop.Add(stage, stage.OnGround(x, z), size, color, snow, stage.SideA, birds));
        }
        Outcrop.RemoveBuried(stage.SideA, solids);

        for (int i = 0; i < 34; i++)            // loose stones along the water
        {
            float x = stage.Between(-24, -5.5f);
            float z = stage.Between(-14, 6.5f);
            if (MathF.Abs(OnHeadland(x, z)) > 1.2f) continue;
            float size = stage.Between(0.25f, 0.8f);
            Scenery.Rock.Add(stage, stage.OnGround(x, z), new(size, size * 0.7f, size), Rock.Jitter(stage.Rng, 0.2f));
        }
        // The nearest ones are the darkest: something has to tell the eye where the picture begins.
        (float X, float Z, float Size)[] inFront =
        [
            (-12.6f, 18.2f, 1.1f), (-11.3f, 19.2f, 0.7f),
            (9.6f, 21.0f, 1.0f), (11.2f, 20.6f, 0.7f), (8.3f, 20.1f, 0.45f),
        ];
        foreach (var (x, z, size) in inFront)
        {
            Scenery.Rock.Add(stage, stage.OnGround(x, z), new(size, size * 0.8f, size), Rock.Jitter(stage.Rng, 0.2f),
                snow: 0.2f);
        }
    }

    /// <summary>A rock in the sea on the right, with ledges for everybody.</summary>
    public static void RaiseSkerry(Stage stage)
    {
        (Vector3 At, Vector3 Size, float Snow, int Birds)[] crags =
        [
            (new(13.6f, 0, -1.2f), new(3.9f, 2.6f, 2.8f), 0.50f, 15),
            (new(18.6f, 0, -4.6f), new(4.4f, 5.4f, 3.4f), 0.56f, 9),
            (new(18.0f, 0, 1.0f), new(3.2f, 1.8f, 2.2f), 0.50f, 10),
            (new(9.4f, 0, 1.2f), new(1.9f, 0.9f, 1.4f), 0.40f, 5),
        ];
        var solids = new List<Func<Vector3, float>>();
        foreach (var (at, size, snow, birds) in crags)
            solids.Add(Outcrop.Add(stage, at, size, Rock.Jitter(stage.Rng, 0.1f), snow, stage.SideB, birds));
        Outcrop.RemoveBuried(stage.SideB, solids);
    }
}
