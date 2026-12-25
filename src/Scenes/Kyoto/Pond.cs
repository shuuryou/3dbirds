using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Kyoto;

/// <summary>
/// The pond in the middle of the garden: its outline, the boulders around it, petals on it and koi in it.
/// </summary>
static class Pond
{
    public const float Level = -0.42f;      // meters

    static readonly Vector2 Middle = new(0.2f, -3.2f);
    static readonly Vector2 Radii = new(10.2f, 7.6f);
    static readonly Vector3[] Stones = [Hex(0x8B8A84), Hex(0x77776F), Hex(0x9A958A), Hex(0x6C7068)];

    /// <summary>Roughly how many meters it is to the water; below zero is in it.</summary>
    public static float ToShore(float x, float z)
    {
        var place = (new Vector2(x, z) - Middle) / Radii;
        // An ellipse would look like a swimming pool, so the edge wanders in and out.
        float angle = MathF.Atan2(place.Y, place.X);
        float edge = 1 + 0.10f * MathF.Sin(angle * 3 + 0.6f) + 0.05f * MathF.Sin(angle * 5 + 2);
        return (place.Length() - edge) * Radii.Y;
    }

    static Vector3 OnShore(float angle)
    {
        var way = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        float share = 1;
        while (ToShore(Middle.X + way.X * Radii.X * share, Middle.Y + way.Y * Radii.Y * share) < 0)
            share += 0.02f;
        while (ToShore(Middle.X + way.X * Radii.X * share, Middle.Y + way.Y * Radii.Y * share) > 0)
            share -= 0.02f;
        return new Vector3(Middle.X + way.X * Radii.X * share, Level, Middle.Y + way.Y * Radii.Y * share);
    }

    public static void Fill(Stage stage) =>
        stage.Water = new Water(Level, Hex(0x34503F), Chop: 0.13f, ReflectsWorld: true,
            Area: (new(-10.4f, -12.1f), new(12.1f, 4.3f)));

    /// <summary>
    /// Boulders shoulder to shoulder, as in every old garden, with the larger ones where the eye should rest.
    /// </summary>
    public static void LineWithStones(Stage stage)
    {
        const int count = 46;
        for (int i = 0; i < count; i++)
        {
            float angle = (i + stage.Between(-0.3f, 0.3f)) * MathF.Tau / count;
            bool isNear = MathF.Sin(angle) > 0.2f;
            var spot = OnShore(angle);
            float size = stage.Between(0.35f, 0.75f) * (isNear ? 0.62f : 1.1f);
            AddBoulder(stage, spot, new Vector3(size * 1.35f, size, size), isNear ? 2 : 1);
        }
        AddBoulder(stage, new(-5.2f, Level, -1.2f), new(1.0f, 0.75f, 0.7f));        // the crane and the turtle:
        AddBoulder(stage, new(-3.9f, Level, -0.6f), new(0.8f, 0.36f, 0.6f));        // two islands of one stone each
    }

    public static void AddBoulder(Stage stage, Vector3 at, Vector3 size, int detail = 2)
    {
        var stone = Stones[stage.Rng.Next(Stones.Length)];
        stage.Solid.Blob(at, size, detail, lumpiness: 0.16f, stage.Rng.Next(), direction =>
        {
            float moss = SmoothStep(0.45f, 0.85f, direction.Y + 0.25f * Noise(direction.X * 4 + at.X, direction.Z * 4));
            return Mix(stone, StoneLantern.Moss, moss * 0.8f).Jitter(stage.Rng, 0.10f);
        });
    }

    /// <summary>
    /// The Japanese have a word for petals that drift together on the water: hana-ikada, a raft of flowers. Every raft
    /// is one mesh that slowly turns and wanders.
    /// </summary>
    public static void FloatPetals(Stage stage)
    {
        (float X, float Z, float Radius, int Petals)[] rafts =
        [
            (-6.6f, -2.6f, 1.6f, 380), (-4.4f, 1.6f, 1.5f, 340), (-1.0f, 2.2f, 1.3f, 220), (-7.0f, -5.6f, 1.3f, 160),
            (2.8f, 1.4f, 1.6f, 220), (6.0f, -1.6f, 1.4f, 170), (0.4f, -1.4f, 1.8f, 170), (-2.6f, -8.2f, 1.6f, 200),
        ];
        foreach (var (x, z, radius, petals) in rafts)
        {
            var raft = new MeshBuilder();
            for (int i = 0; i < petals; i++)
            {
                // Thick in the middle and thin at the edge: the product of two random numbers is usually small.
                float fromMiddle = radius * 1.5f * MathF.Sqrt(stage.Rng.NextSingle() * stage.Rng.NextSingle());
                var spot = OnCircle(stage.Between(0, MathF.Tau), fromMiddle);
                Blossom.AddPetal(raft, spot * new Vector3(1.4f, 0, 0.8f), stage.Rng);
            }
            float seed = stage.Between(0, 100);
            stage.Props.Add(new Prop(raft, time =>
                Matrix4x4.CreateRotationY(0.35f * MathF.Sin(time * 0.05f + seed))
                * Matrix4x4.CreateTranslation(
                    x + 0.5f * MathF.Sin(time * 0.06f + seed * 2),
                    Level + 0.015f,
                    z + 0.25f * MathF.Sin(time * 0.045f + seed))));
        }
    }

    public static void KeepKoi(Stage stage)
    {
        Koi.Add(stage, new(-1.2f, 0.4f), radius: 2.1f, length: 1.25f, speed: 0.42f, breed: 0);
        Koi.Add(stage, new(-0.6f, 0.2f), radius: 2.9f, length: 1.05f, speed: 0.50f, breed: 1);
        Koi.Add(stage, new(3.4f, -0.4f), radius: -1.7f, length: 1.20f, speed: 0.38f, breed: 3);
        Koi.Add(stage, new(3.0f, -0.6f), radius: -2.5f, length: 0.95f, speed: 0.45f, breed: 2);
        Koi.Add(stage, new(-0.4f, 0.8f), radius: 1.5f, length: 0.85f, speed: 0.36f, breed: 3);
        Koi.Add(stage, new(4.4f, -1.4f), radius: 2.2f, length: 1.10f, speed: 0.40f, breed: 0);
    }
}
