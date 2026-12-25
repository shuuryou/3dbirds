using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A climber that pours over the top of a wall, more flowers than leaves. How far it hangs down at each place comes
/// from <see cref="Noise"/>, so it hangs in tongues instead of like a curtain.
/// </summary>
public static class Bougainvillea
{
    static readonly Vector3 Magenta = Hex(0xD23C8A);
    static readonly Vector3 Leaf = Hex(0x4C7C3C);

    /// <param name="from">The top of the wall, on the side toward us.</param>
    /// <param name="drop">How far the longest tongue hangs down, in meters.</param>
    public static void Add(Stage stage, Vector3 from, Vector3 to, float drop, int count)
    {
        var mesh = stage.Solid;
        var along = Vector3.Normalize(to - from);
        var outward = new Vector3(-along.Z, 0, along.X);
        float seed = stage.Between(0, 50);
        mesh.Sway = 0.5f;
        for (int i = 0; i < count; i++)
        {
            float place = stage.Rng.NextSingle();
            float tongue = SmoothStep(0.25f, 0.85f, Noise(place * Vector3.Distance(from, to) * 0.9f + seed, 2));
            float down = MathF.Pow(stage.Rng.NextSingle(), 1.4f) * (0.25f + tongue * drop);
            float bulge = stage.Between(0.05f, 0.40f) * (1 - 0.5f * down / drop);
            var at = Vector3.Lerp(from, to, place) + outward * bulge + new Vector3(0, 0.32f * tongue + 0.1f - down, 0);

            var color = (i % 4 == 0 ? Leaf : Magenta).Jitter(stage.Rng, 0.25f);
            float turn = stage.Between(0, MathF.Tau);
            var across = new Vector3(MathF.Cos(turn), MathF.Sin(turn), stage.Between(-0.6f, 0.6f)) * 0.10f;
            var other = new Vector3(-MathF.Sin(turn), MathF.Cos(turn), stage.Between(-0.6f, 0.6f)) * 0.10f;
            mesh.Quad(at - across, at - other, at + across, at + other, color);
        }
        mesh.Sway = 0;
    }
}
