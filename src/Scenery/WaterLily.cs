using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>Water lilies: round leaves with a slit, flat on the water, and a white flower here and there.</summary>
public static class WaterLily
{
    static readonly Vector3 PadGreen = Hex(0x5C7A3C);
    static readonly Vector3 PadRust = Hex(0x9A6A34);
    static readonly Vector3 Petal = Hex(0xF8F1EC);
    static readonly Vector3 Heart = Hex(0xF0B92E);

    /// <summary>A colony of them, floating.</summary>
    /// <param name="at">Its middle, on the surface of the water.</param>
    /// <param name="flowerShare">How many of the leaves have a flower beside them, 0..1.</param>
    public static void Add(Stage stage, Vector3 at, float radius, int pads, float flowerShare)
    {
        for (int i = 0; i < pads; i++)
        {
            float away = radius * MathF.Sqrt(stage.Rng.NextSingle());
            // Every leaf lies a hair higher than the last, or those that overlap would flicker.
            var spot = at + OnCircle(stage.Between(0, MathF.Tau), away, 0.008f + 0.0006f * i);
            if (stage.Ground(spot.X, spot.Z) > at.Y - 0.1f) continue;
            float size = stage.Between(0.17f, 0.32f);
            float turn = stage.Between(0, MathF.Tau);
            var color = Mix(PadGreen, PadRust, MathF.Pow(stage.Rng.NextSingle(), 2)).Jitter(stage.Rng, 0.12f);
            stage.Solid.At(Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(spot),
                () => AddPad(stage.Solid, size, color));
            if (stage.Rng.NextSingle() < flowerShare)
            {
                var beside = Matrix4x4.CreateTranslation(spot + OnCircle(turn, size * 1.2f, 0.02f));
                stage.Solid.At(beside, () => AddFlower(stage.Solid, 0.17f));
            }
        }
    }

    /// <summary>Around the origin, lying flat. Most of a pie: the missing piece is the slit.</summary>
    public static void AddPad(MeshBuilder mesh, float radius, Vector3 color)
    {
        const int slices = 11;
        const float slit = 0.45f;               // radians
        for (int i = 0; i < slices; i++)
        {
            float from = slit / 2 + i * (MathF.Tau - slit) / slices;
            float to = slit / 2 + (i + 1) * (MathF.Tau - slit) / slices;
            mesh.Tri(default, OnCircle(from, radius, 0.012f), OnCircle(to, radius, 0.012f), color,
                color * 0.92f, color * 0.92f);
        }
    }

    /// <summary>Around the origin, opening upward: three rings of petals, each steeper than the last.</summary>
    public static void AddFlower(MeshBuilder mesh, float radius)
    {
        const int petals = 8;
        for (int ring = 0; ring < 3; ring++)
        {
            float rise = 0.30f + 0.42f * ring;                  // radians above the water
            float reach = radius * (1 - 0.18f * ring);
            for (int i = 0; i < petals; i++)
            {
                float angle = (i + ring * 0.5f) * MathF.Tau / petals;
                var tip = OnCircle(angle, reach * MathF.Cos(rise), reach * MathF.Sin(rise));
                var left = OnCircle(angle - 0.30f, reach * 0.55f, reach * 0.42f * MathF.Sin(rise));
                var right = OnCircle(angle + 0.30f, reach * 0.55f, reach * 0.42f * MathF.Sin(rise));
                mesh.Quad(default, left, tip, right, Petal * (0.90f + 0.05f * ring));
            }
        }
        mesh.Ball(new(0, radius * 0.28f, 0), new Vector3(0.20f, 0.18f, 0.20f) * radius, detail: 1, Heart);
    }
}
