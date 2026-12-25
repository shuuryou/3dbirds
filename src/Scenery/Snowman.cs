using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Three balls of snow, a carrot, some coal, a scarf, a saucepan and a broom. The recipe is very old.
/// </summary>
public static class Snowman
{
    static readonly Vector3 Snow = Hex(0xEDF2FB);
    static readonly Vector3 Coal = Hex(0x1B1A1E);
    static readonly Vector3 Wool = Hex(0xB8303A);

    /// <summary>The middle one of the three balls: where it is, and half its size in each direction.</summary>
    static readonly Vector3 BellyCenter = new(0, 1.23f, 0.01f);
    static readonly Vector3 Belly = new(0.50f, 0.45f, 0.49f);

    /// <param name="yaw">Degrees: 0 faces the viewer, more turns it to the right. About 2.3 meters high.</param>
    public static void Add(Stage stage, Vector3 at, float yaw)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            int seed = stage.Rng.Next();
            mesh.Blob(new(0, 0.48f, 0), new(0.72f, 0.60f, 0.70f), detail: 3, lumpiness: 0.018f, seed, _ => Snow);
            mesh.Blob(BellyCenter, Belly, detail: 3, lumpiness: 0.018f, seed + 1,
                _ => Snow);
            mesh.Blob(new(0, 1.82f, 0.03f), new(0.34f, 0.33f, 0.33f), detail: 3, lumpiness: 0.015f, seed + 2,
                _ => Snow);
            AddFace(mesh);
            AddScarf(mesh);
            AddHat(mesh);
            foreach (float y in new[] { 1.05f, 1.27f, 1.47f })
                mesh.Ball(new(0, y, 0.485f - 0.22f * MathF.Abs(y - 1.23f)), new(0.045f), detail: 1, Coal);
            AddArms(mesh);
        });
    }

    static void AddFace(MeshBuilder mesh)
    {
        foreach (int side in new[] { -1, 1 })
            mesh.Ball(new(side * 0.12f, 1.90f, 0.325f), new(0.042f, 0.048f, 0.03f), detail: 1, Coal);
        mesh.Tube(new(0, 1.81f, 0.32f), new(0.03f, 1.79f, 0.68f), 0.050f, 0.006f, 7, Hex(0xE8792A));
        for (int i = -2; i <= 2; i++)       // a smile of five pieces of coal
            mesh.Ball(new(i * 0.058f, 1.675f + 0.012f * i * i, 0.315f), new(0.020f), detail: 0, Coal);
    }

    static void AddScarf(MeshBuilder mesh)
    {
        var ring = Enumerable.Range(0, 13).Select(i => OnCircle(i * MathF.Tau / 12, 0.33f, 1.575f)).ToArray();
        mesh.Hose(ring, [.. ring.Select(_ => 0.075f)], sides: 7, Wool, helper: Vector3.UnitY);
        for (int i = 0; i < 4; i++)         // the end that hangs down, in stripes
        {
            var stripe = i % 2 == 0 ? Wool : Hex(0xF0E4CC);
            // It lies on the belly, so every stripe is turned the way the snow faces in that place.
            float right = 0.20f / Belly.X;
            float up = (1.44f - 0.13f * i - BellyCenter.Y) / Belly.Y;
            var direction = new Vector3(right, up, MathF.Sqrt(1 - right * right - up * up));
            var outward = Vector3.Normalize(direction / Belly);
            var turn = Matrix4x4.CreateFromYawPitchRoll(MathF.Atan2(outward.X, outward.Z), -MathF.Asin(outward.Y), 0);
            var place = BellyCenter + direction * Belly + outward * 0.03f;
            mesh.At(turn * Matrix4x4.CreateTranslation(place), () =>
                mesh.Box(Vector3.Zero, new(0.17f, 0.14f, 0.05f), stripe));
        }
    }

    static void AddHat(MeshBuilder mesh)
    {
        var enamel = Hex(0x3A5C88);
        mesh.At(Matrix4x4.CreateRotationZ(-0.14f) * Matrix4x4.CreateTranslation(0.03f, 2.08f, 0.02f), () =>
        {
            mesh.Tube(new(0, 0, 0), new(0, 0.26f, 0), 0.25f, 0.235f, 14, enamel);
            mesh.Tube(new(0.22f, 0.05f, 0), new(0.60f, 0.09f, 0.05f), 0.025f, 0.030f, 6, Coal);
            mesh.Ball(new(0, 0.27f, 0), new(0.21f, 0.06f, 0.21f), detail: 2, Snow);
        });
    }

    static void AddArms(MeshBuilder mesh)
    {
        var twig = Hex(0x4A382C);
        mesh.Tube(new(0.40f, 1.36f, 0), new(0.98f, 1.62f, 0.14f), 0.026f, 0.014f, 5, twig);
        mesh.Tube(new(0.82f, 1.55f, 0.10f), new(0.96f, 1.80f, 0.08f), 0.013f, 0.007f, 4, twig);
        mesh.Tube(new(-0.40f, 1.34f, 0), new(-0.80f, 1.30f, 0.26f), 0.026f, 0.018f, 5, twig);
        // The broom stands in the snow by itself. The hand is only for show.
        mesh.Tube(new(-0.84f, 0.10f, 0.30f), new(-0.78f, 1.95f, 0.24f), 0.022f, 0.022f, 6, Hex(0x9A7448));
        mesh.Tube(new(-0.775f, 1.90f, 0.24f), new(-0.75f, 2.45f, 0.22f), 0.05f, 0.19f, 8, Hex(0xB08A4C));
    }
}
