using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A fire in a ring of stones: logs, flames that never stand still, sparks, smoke, and a real lamp.</summary>
public static class Campfire
{
    const int Sparks = 7;
    const float RingRadius = 0.72f;         // meters

    static readonly Vector3 Stone = Hex(0x6A6568);
    static readonly Vector3 Charred = Hex(0x2E2420);
    static readonly Vector3 LightColor = Hex(0xFF9A45);

    /// <param name="power">Of its light, see <see cref="Lamp"/>.</param>
    public static void Add(Stage stage, Vector3 at, float power = 55)
    {
        var mesh = stage.Solid;
        mesh.Blob(at + new Vector3(0, -0.02f, 0), new(0.95f, 0.09f, 0.95f), 2, 0.1f, stage.Rng.Next(),
            _ => Hex(0x4A4448).Jitter(stage.Rng, 0.2f));                // the snow has melted down to the ground
        for (int i = 0; i < 10; i++)
        {
            var spot = at + OnCircle(i * MathF.Tau / 10, RingRadius, 0.08f);
            mesh.Blob(spot, new(0.21f, 0.17f, 0.19f), 1, 0.2f, stage.Rng.Next(), _ => Stone.Jitter(stage.Rng, 0.15f));
        }
        for (int i = 0; i < 6; i++)         // logs that lean together in the middle
        {
            float angle = i * MathF.Tau / 6 + stage.Between(-0.2f, 0.2f);
            mesh.Tube(at + OnCircle(angle, 0.62f, 0.10f), at + OnCircle(angle, 0.05f, 0.52f), 0.075f, 0.06f, 6,
                Charred.Jitter(stage.Rng, 0.2f), endColor: Hex(0x6A2A14));
        }
        AddFlames(stage, at);
        AddSparks(stage, at);
        stage.Lamps.Add(new Lamp(at + new Vector3(0, 0.95f, 0.1f), LightColor, power, Reach: 17, Halo: 2.1f,
            Flicker: 0.22f));
        stage.Smoke.Add(new SmokeSource(at + new Vector3(0, 1.6f, 0), Size: 0.5f, Drift: new(0.45f, 0, -0.1f)));
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 1.0f, 0), new(1.2f, 1.8f, 1.2f)));
    }

    /// <summary>
    /// A flame is a pointed tongue that keeps its shape while it is stretched, squeezed and tilted, each at its own
    /// pace. Seven of them, and nobody can tell that nothing is burning.
    /// </summary>
    static void AddFlames(Stage stage, Vector3 at)
    {
        (float X, float Z, float Height, uint Color)[] tongues =
        [
            (0, 0, 1.30f, 0xFF7A1E), (0.17f, 0.10f, 0.95f, 0xFF6414), (-0.18f, 0.06f, 1.02f, 0xFF7018),
            (0.05f, -0.18f, 0.85f, 0xFF5A10), (0.03f, 0.12f, 0.86f, 0xFFC04A), (-0.08f, 0.16f, 0.62f, 0xFFD070),
            (0.12f, 0.17f, 0.55f, 0xFFD884),
        ];
        for (int i = 0; i < tongues.Length; i++)
        {
            var (x, z, height, color) = tongues[i];
            var flame = new MeshBuilder { Glow = 1.7f };
            flame.Tube(Vector3.Zero, new(0, 0.32f, 0), 0.10f, 0.20f, 7, Hex(color), caps: false);
            flame.Tube(new(0, 0.32f, 0), new(0, 1, 0), 0.20f, 0, 7, Hex(color), caps: false,
                endColor: Hex(0xE03A08));
            var place = Matrix4x4.CreateTranslation(at + new Vector3(x, 0.14f, z));
            float phase = i * 2.4f;
            float pace = 1 + 0.13f * i;
            stage.Props.Add(new Prop(flame, time =>
            {
                float flicker = MathF.Sin(time * 9.1f * pace + phase) + 0.6f * MathF.Sin(time * 15.7f * pace + phase);
                float tall = height * (1 + 0.16f * flicker);
                float wide = 0.95f - 0.10f * flicker;       // what it gains in height it loses in width
                return Matrix4x4.CreateScale(wide, tall, wide)
                    * Matrix4x4.CreateRotationZ(0.13f * MathF.Sin(time * 4.3f * pace + phase))
                    * place;
            }));
        }
    }

    /// <summary>Cinders that spiral up and go out. Like smoke, their place follows from the time alone.</summary>
    static void AddSparks(Stage stage, Vector3 at)
    {
        for (int i = 0; i < Sparks; i++)
        {
            var spark = new MeshBuilder { Glow = 3 };
            spark.Tube(new(0, -0.03f, 0), new(0, 0.03f, 0), 0.03f, 0, 4, Hex(0xFFA040));
            float pace = 0.26f + 0.05f * i;                 // lives per second
            float phase = i * 0.37f;
            stage.Props.Add(new Prop(spark, time =>
            {
                float lives = time * pace + phase;
                float age = lives % 1;
                float turn = age * 5 + MathF.Floor(lives) * 2.3f + i;
                var spot = OnCircle(turn, 0.15f + 0.5f * age, 0.9f + 3.1f * age);
                return Matrix4x4.CreateScale(1 - age * age)
                    * Matrix4x4.CreateTranslation(at + spot + new Vector3(0.7f * age * age, 0, 0));
            }));
        }
    }
}
