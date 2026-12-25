using System.Numerics;
using Birds3D.Engine;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Beetles with a light in their tail, on a warm night. Each one is a soft little ball of light that wanders about,
/// glows up, and goes out again for longer than one expects. One never sees them fly, only where they have been.
/// </summary>
public static class Fireflies
{
    const float Radius = 0.21f;             // meters; most of that is only a shimmer around the beetle

    static readonly Vector3 Light = Hex(0xD8FF6A);

    /// <param name="from">One corner of the box in which they live; heights are above the ground.</param>
    /// <param name="lights">Decides when they are about.</param>
    /// <param name="rng">Chance of their own, so that nothing else in the scene changes because of them.</param>
    public static void Add(Stage stage, Vector3 from, Vector3 to, int count, LightSwitch lights, Random rng)
    {
        float Between(float low, float high) => low + (high - low) * rng.NextSingle();
        for (int i = 0; i < count; i++)
        {
            var spot = stage.OnGround(Between(from.X, to.X), Between(from.Z, to.Z));
            spot.Y += Between(from.Y, to.Y);
            AddOne(stage, spot, start: Between(0, 100), period: Between(3.2f, 6.5f), lights);
        }
    }

    /// <param name="period">Seconds from one glow to the next.</param>
    static void AddOne(Stage stage, Vector3 home, float start, float period, LightSwitch lights)
    {
        var ball = new MeshBuilder();
        ball.Ball(Vector3.Zero, new(Radius), detail: 1, Light);

        // Waves that do not fit into each other never repeat, see Lamp.PowerAt.
        Matrix4x4 PlaceAt(float time) => Matrix4x4.CreateTranslation(home + new Vector3(
            1.3f * MathF.Sin(time * 0.31f + start) + 0.4f * MathF.Sin(time * 0.83f + start * 3),
            0.35f * MathF.Sin(time * 0.47f + start * 2),
            0.9f * MathF.Cos(time * 0.27f + start)));

        Vector4 GlowAt(float time)
        {
            float round = (time + start) / period % 1;
            float glow = Mathematics.SmoothStep(0, 0.10f, round) * Mathematics.SmoothStep(0.42f, 0.15f, round);
            return Vector4.One with { W = glow * lights.Level };
        }

        stage.Props.Add(new Prop(ball, PlaceAt, SurfaceKind.Halo, GlowAt));
    }
}
