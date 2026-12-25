using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A distant mountain: a cone whose rings are pushed in and out by noise.</summary>
public static class Mountain
{
    const int Around = 72;
    const int Rings = 16;
    const float Crater = 0.035f;            // radius of the crater of a volcano, as a share of that of the mountain

    /// <param name="snowLine">Share of the height above which it is snow, 0..1.</param>
    /// <param name="rough">How craggy the slopes are; 0 is a perfect cone.</param>
    /// <param name="snowEdge">How ragged the lower edge of the snow is, as a share of the height.</param>
    /// <param name="volcano">Slopes that sweep up to a flat crater rim instead of a peak.</param>
    public static void Add(Stage stage, Vector3 at, float radius, float height, Vector3 rock, Vector3 snow,
        float snowLine, float rough = 0.35f, bool volcano = false, float snowEdge = 0.3f)
    {
        int seed = stage.Rng.Next(1000);

        // ring 0 is the summit or the rim of the crater, the last ring is the foot.
        Vector3 Surface(int step, int ring)
        {
            float down = MathF.Max(ring / (float)Rings, volcano ? Crater : 0);
            float angle = step * MathF.Tau / Around;
            float crags = Crags(angle, down, seed) * rough * FadeAtEnds(down);
            float slope = MathF.Pow(1 - down, volcano ? 1.55f : 1.15f);
            if (volcano) slope = MathF.Min(slope, 0.925f + 0.007f * MathF.Sin(angle * 3));
            return at + OnCircle(angle, radius * down * (1 + crags), height * slope * (1 + crags * 0.7f));
        }

        for (int step = 0; step < Around; step++)
        {
            // The inside of the crater; from below, only the far side of its rim can be seen.
            var floor = at + new Vector3(0, height * 0.88f, 0);
            if (volcano) stage.Solid.Tri(floor, Surface(step, 0), Surface(step + 1, 0), snow);
            for (int ring = 0; ring < Rings; ring++)
            {
                var a = Surface(step, ring);
                var b = Surface(step + 1, ring);
                var c = Surface(step + 1, ring + 1);
                var d = Surface(step, ring + 1);

                float level = ((a + b + c + d) / 4 - at).Y / height;
                float ragged = Noise(step * 0.9f + seed, ring * 0.6f) * snowEdge - snowEdge / 2;
                bool isSnow = level + ragged > snowLine;
                stage.Solid.Quad(a, b, c, d, isSnow ? snow.Jitter(stage.Rng, 0.03f) : rock.Jitter(stage.Rng, 0.09f));
            }
        }
    }

    /// <summary>Broad ridges plus finer ones at half the strength, around zero.</summary>
    static float Crags(float angle, float down, int seed)
    {
        float x = MathF.Cos(angle);
        float z = MathF.Sin(angle);
        float broad = Noise(x * 4 + seed + down * 3, z * 4 + seed);
        float fine = Noise(x * 11 + seed, z * 11 + down * 7);
        return broad - 0.5f + 0.5f * (fine - 0.5f);
    }

    /// <summary>No crags at the summit and the foot, so both stay tidy.</summary>
    static float FadeAtEnds(float down) => MathF.Min(1, down * 4) * MathF.Min(1, (1 - down) * 3);
}
