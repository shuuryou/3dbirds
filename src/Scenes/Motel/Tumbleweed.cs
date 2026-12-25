using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Motel;

/// <summary>
/// A dry bush that has let go of its root and now sees the world. It crosses the road now and then, and does not look
/// left or right. (It scatters its seeds that way, a quarter of a million of them. It is not lost, it is working.)
/// </summary>
static class Tumbleweed
{
    const float Radius = 0.55f;
    const float RoundSeconds = 46;          // from one crossing to the next
    const float Speed = 2.6f;               // meters per second
    const float InFront = 0.6f;             // Z, on the right side of the road
    const float Behind = -11.5f;            // Z, behind the motel and between two cacti
    const float Wander = 0.6f;              // meters that it strays to either side

    /// <param name="start">Seconds that it is ahead.</param>
    public static void Add(Stage stage, float start)
    {
        var mesh = new MeshBuilder();
        for (int twig = 0; twig < 42; twig++)
        {
            // Every twig is a bent piece of a circle on the surface of the ball, each turned its own way.
            var turn = Matrix4x4.CreateFromYawPitchRoll(stage.Between(0, 6.28f), stage.Between(0, 6.28f), 0);
            float inside = stage.Between(0.65f, 1);
            mesh.At(turn, () =>
            {
                var color = Hex(0xA98250).Jitter(stage.Rng, 0.25f);
                for (int i = 0; i < 6; i++)
                    mesh.Tube(OnCircle(i * 0.42f, Radius * inside), OnCircle((i + 1) * 0.42f, Radius * inside), 0.014f,
                        0.012f,
                        3, color, caps: false);
            });
        }
        stage.Props.Add(new Prop(mesh, time =>
        {
            float gone = (time + start) % RoundSeconds * Speed;
            float x = 40 - gone;
            float z = PathAt(x);
            float heading = MathF.Atan2(PathAt(x - 0.1f) - z, 0.1f);
            // What rolls without slipping turns by the way it went, divided by its radius. On the slanting stretch that
            // way is about a third of the detour longer. The hops are its own idea.
            float rolled = gone + 0.35f * (InFront - z);
            float hop = 0.55f * MathF.Pow(MathF.Abs(MathF.Sin(gone * 0.42f)), 2)
                * (0.4f + 0.6f * Noise(gone * 0.2f, 4));
            var place = new Vector3(x, stage.Ground(x, z) + Radius * 0.92f + hop, z);
            return Matrix4x4.CreateRotationZ(rolled / Radius) * Matrix4x4.CreateRotationY(heading)
                * Matrix4x4.CreateTranslation(place);
        }));
    }

    /// <summary>
    /// Its way over the map: Z for every X. It comes in front of the power line, crosses the road at a slant, and is
    /// gone behind the motel. There is nothing to run into on that way, not even with its little detours.
    /// </summary>
    static float PathAt(float x)
    {
        float slant = SmoothStep(13, -3.5f, x);
        return float.Lerp(InFront, Behind, slant) + MathF.Sin(x * 0.13f) * Wander;
    }
}
