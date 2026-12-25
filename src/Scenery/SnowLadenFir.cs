using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A fir on a fell in Lapland. Fog freezes onto it for months until there is no tree left to see, only a white
/// statue of one. In Finnish that has a word of its own: tykky. So this is not a tree with snow on it but one closed
/// skin of snow, a wavy candle, with some dark needles showing where the boughs hang over.
/// </summary>
public sealed class SnowLadenFir
{
    static readonly Vector3 Snow = Hex(0xEFF4FD);
    static readonly Vector3 SnowInShade = Hex(0xA9BCE0);
    static readonly Vector3 Needles = Hex(0x22332F);

    readonly float _height;
    readonly float _radius;
    readonly float _boughs;                 // how many layers of branches
    readonly float _seed;
    readonly Vector3 _lean;                 // where the top has bent to under the weight, in meters

    SnowLadenFir(Stage stage, float height, float bend)
    {
        _height = height;
        _radius = height * stage.Between(0.15f, 0.20f);
        _boughs = MathF.Max(4, height * stage.Between(0.95f, 1.25f));
        _seed = stage.Between(0, 500);
        _lean = OnCircle(stage.Between(0, MathF.Tau), height * bend);
    }

    /// <param name="bend">How far the top hangs over, as a share of the height; 0 stands straight.</param>
    /// <param name="detail">1 for the foreground, 0.5 or less for trees far away.</param>
    /// <param name="perches">Receives the top and the boughs on which a bird can sit.</param>
    public static void Add(Stage stage, Vector3 at, float height, float bend = 0.05f, float detail = 1,
        List<Perch>? perches = null)
    {
        var tree = new SnowLadenFir(stage, height, bend);
        int around = Math.Max(8, (int)(28 * detail));
        int upward = Math.Max(8, (int)(tree._boughs * 5 * detail));
        stage.Solid.AddSurface(around, upward, (u, v) => at + tree.Skin(u, v), tree.ColorAt);
        if (perches == null) return;

        tree.AddPerches(stage, at, perches);
        var radii = new Vector3(tree._radius * 1.1f, height * 0.5f, tree._radius * 1.1f);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, height * 0.45f, 0), radii));
    }

    /// <summary>The skin of the statue: u runs around it, v from the top (0) to the foot (1).</summary>
    Vector3 Skin(float u, float v)
    {
        v = Math.Clamp(v, 0, 1);
        float up = 1 - v;
        // Noise asks for a place, not an angle: a place on a circle, so that the end fits the beginning.
        var around = OnCircle(-u * MathF.Tau, 1);
        float uneven = Noise(around.X * 1.6f + _seed, around.Z * 1.6f + up * 3);

        // Every bough starts wide below and narrows up to the next one. The noise lifts them here and there, or they
        // would be the rings of a lampshade.
        float bough = up * _boughs + uneven * 1.7f;
        float inBough = bough - MathF.Floor(bough);
        float bulge = 0.70f + 0.42f * SmoothStep(0, 0.22f, inBough) * (1 - 0.75f * inBough);
        float clump = Noise(around.X * 3.1f + MathF.Floor(bough) * 5.3f, around.Z * 3.1f + _seed);

        float candle = MathF.Pow(v, 0.62f) * (1 - 0.18f * SmoothStep(0.8f, 1, v));
        float fine = Noise(around.X * 6.5f + _seed, around.Z * 6.5f + up * _boughs * 2.6f);
        float lumps = 0.62f + 0.62f * clump + 0.24f * fine;
        float reach = _radius * candle * bulge * lumps + 0.04f * SmoothStep(0, 0.05f, v);
        float droop = _lean.Length() * up * up * up * 0.55f;
        float height = up * _height - droop - 0.25f * v;
        return around * reach + _lean * (up * up * up) + new Vector3(0, height, 0);
    }

    Vector3 ColorAt(float u, float v, Vector3 normal)
    {
        var snow = Mix(SnowInShade, Snow, normal.Y * 0.8f + 0.55f);
        float hangsOver = SmoothStep(-0.15f, -0.65f, normal.Y);
        float isBare = SmoothStep(0.40f, 0.70f, Noise(u * 17 + _seed, v * 11));
        return Mix(snow, Needles, hangsOver * (0.15f + 0.85f * isBare));
    }

    void AddPerches(Stage stage, Vector3 at, List<Perch> perches)
    {
        const float gap = 0.75f;            // meters
        const int tries = 70;
        perches.Add(new Perch(at + Skin(0, 0), Vector3.UnitY));
        for (int i = 0; i < tries; i++)
        {
            float u = stage.Between(0, 1);
            float v = stage.Between(0.12f, 0.72f);
            var spot = at + Skin(u, v);
            // Go up from the widest part of a bough to where its snow is flat enough for two feet.
            var above = at + Skin(u, v - 0.02f);
            bool isFlat = (above - spot).Y < 0.75f * Vector3.Distance(above, spot);
            var outward = Vector3.Normalize((spot - at) with { Y = 0 });
            bool isFree = perches.All(perch => Vector3.Distance(perch.Position, spot) > gap);
            if (isFlat && isFree && outward.Z > -0.2f) perches.Add(new Perch(spot, outward));
        }
    }
}
