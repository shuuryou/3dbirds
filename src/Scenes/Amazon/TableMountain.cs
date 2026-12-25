using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Amazon;

/// <summary>
/// A tepui: a table of sandstone with walls of hundreds of meters, and on top a world that has been alone for so long
/// that it has its own frogs. The rain that fell on it an hour ago is coming down now, all in one place.
/// </summary>
static class TableMountain
{
    const float TopShare = 0.10f;           // of the sheet: the plateau
    const float WallShare = 0.62f;          // down to here it is rock, below it is rubble with forest on it

    static readonly Vector3 Rock = Hex(0x8F7468);
    static readonly Vector3 DarkRock = Hex(0x54484A);
    static readonly Vector3 Forest = Hex(0x3F6A3C);

    /// <param name="at">Foot of the wall, in the middle.</param>
    /// <param name="size">Half the width, the height, and how far the rubble comes forward, in meters.</param>
    /// <param name="fallAt">Where the water comes over the edge, -1 (left end) to 1 (right end).</param>
    public static void Add(Stage stage, Vector3 at, Vector3 size, float? fallAt = null)
    {
        float seed = stage.Between(0, 100);

        Vector3 Point(float u, float v)
        {
            float across = u * 2 - 1;
            float rim = size.Y * (0.93f + 0.10f * Noise(u * 9 + seed, 1) + 0.03f * Noise(u * 40 + seed, 5));
            float ends = 1 - MathF.Pow(MathF.Abs(across), 9);
            float notch = fallAt is { } fall ? 0.05f * size.Y * SmoothStep(0.045f, 0.01f, MathF.Abs(across - fall)) : 0;
            float flutes = (Noise(u * 34 + seed, 3) - 0.5f) * 0.12f * size.X;

            if (v < TopShare)
                return at + new Vector3(across * size.X, (rim - notch) * ends, flutes - size.Z * (1 - v / TopShare));
            if (v < WallShare)
            {
                float down = (v - TopShare) / (WallShare - TopShare);
                float bulge = flutes * (1 - 0.4f * down) + 0.05f * size.X * down;
                return at + new Vector3(across * size.X * (1 + 0.05f * down),
                    float.Lerp(rim - notch, 0.34f * size.Y, down) * ends,
                    bulge);
            }
            float slope = (v - WallShare) / (1 - WallShare);
            float lumps = 0.05f * size.Y * Noise(u * 60 + seed, v * 30);
            return at + new Vector3(across * size.X * (1.05f + 0.25f * slope),
                (0.34f * size.Y * MathF.Pow(1 - slope, 1.3f) + lumps) * ends, 0.05f * size.X + slope * size.Z);
        }

        stage.Solid.AddSurface(120, 30, Point, (u, v, _) =>
        {
            if (v <= TopShare) return Forest;
            float streaks = Noise(u * 90 + seed, v * 3);
            float layers = Noise(3, v * 42 + 0.6f * Noise(u * 8, 2));
            var rock = Mix(Rock, DarkRock, 0.75f * streaks) * (0.80f + 0.35f * layers);
            float green = SmoothStep(WallShare - 0.14f, WallShare + 0.05f, v + 0.20f * (Noise(u * 50, v * 20) - 0.5f));
            float ledge = 0.6f * SmoothStep(0.68f, 0.80f, Noise(u * 16 + seed, v * 24));
            return Mix(rock, Forest, MathF.Max(green, ledge));
        });

        if (fallAt is { } spot)
        {
            var edge = Point(spot / 2 + 0.5f, TopShare + 0.01f);
            AddWaterfall(stage, edge, Point(spot / 2 + 0.5f, WallShare), size.X * 0.030f);
        }
    }

    /// <summary>
    /// Water falls faster and faster, so it tears into veils with more and more air in between. Behind them hangs a
    /// white ribbon that stands still. In front the veils come down, each a prop of its own that starts again at the
    /// top.
    /// </summary>
    static void AddWaterfall(Stage stage, Vector3 top, Vector3 bottom, float width)
    {
        var white = Hex(0xE4EEF0);
        var forward = new Vector3(0, 0, width * 0.9f);
        var half = new Vector3(width / 2, 0, 0);
        stage.Solid.Glow = 0.18f;
        stage.Solid.Quad(top - half + forward, top + half + forward, bottom + half * 1.7f + forward * 1.6f,
            bottom - half * 1.7f + forward * 1.6f, white * 0.88f);
        stage.Solid.Glow = 0;

        const int veils = 16;
        const float fallSeconds = 5.5f;
        for (int i = 0; i < veils; i++)
        {
            var veil = new MeshBuilder { Glow = 0.35f };
            float place = stage.Between(-0.7f, 0.7f);
            float length = stage.Between(3, 6) * width * 0.5f;
            var edge = half * stage.Between(0.35f, 0.6f);
            var tail = new Vector3(0, length, 0);
            veil.Tri(-edge, edge, tail, white);             // like a comet: a head below, and a long tail
            veil.Tri(-edge, edge, tail * -0.25f, white);
            float delay = (i + stage.Between(0, 0.7f)) / veils;
            stage.Props.Add(new Prop(veil, time =>
            {
                float progress = (time / fallSeconds + delay) % 1;
                float fallen = 0.25f * progress + 0.75f * progress * progress;
                float size = SmoothStep(0, 0.12f, progress) * SmoothStep(1, 0.92f, progress) + 0.001f;
                // The tail is never longer than the way that the water has come, or it would stick out above the edge.
                float stretch = MathF.Min(size * (0.6f + progress), fallen * (top.Y - bottom.Y) / length + 0.001f);
                var position = Vector3.Lerp(top, bottom, fallen) + forward * (1.3f + 0.7f * fallen)
                    + half * place * (1 + 0.7f * fallen);
                return Matrix4x4.CreateScale(size, stretch, 1) * Matrix4x4.CreateTranslation(position);
            }));
        }
        var spray = bottom + forward * 2 - new Vector3(0, 2, 0);
        stage.Smoke.Add(new SmokeSource(spray, Size: 5, Drift: new(0.6f, 0, 0.4f)));
    }
}
