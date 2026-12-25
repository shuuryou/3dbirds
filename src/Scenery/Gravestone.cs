using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

public enum GraveKind { RoundTop, Pointed, Cross, RingCross, Obelisk }

/// <summary>
/// An old gravestone. The ground below it gives way over the centuries, so none stands straight. The names have been
/// illegible for two hundred years.
/// </summary>
public static class Gravestone
{
    static readonly Vector3 Stone = Hex(0x8A909C);
    static readonly Vector3 Moss = Hex(0x5E7058);

    /// <param name="yaw">In degrees; 0 faces the viewer.</param>
    /// <param name="lean">In degrees: to the left (X, below zero to the right) and backward (Y).</param>
    /// <param name="perches">Gets one place, on top.</param>
    public static void Add(Stage stage, Vector3 at, GraveKind kind, float height, float yaw, Vector2 lean,
        List<Perch>? perches = null)
    {
        var mesh = stage.Solid;
        var color = Stone.Jitter(stage.Rng, 0.14f);
        const float toRadians = MathF.PI / 180;
        var place = Matrix4x4.CreateScale(height)
            * Matrix4x4.CreateRotationZ(lean.X * toRadians)
            * Matrix4x4.CreateRotationX(-lean.Y * toRadians)
            * Matrix4x4.CreateRotationY(yaw * toRadians)
            * Matrix4x4.CreateTranslation(at);
        mesh.At(place, () => Carve(mesh, kind, color));

        perches?.Add(new Perch(Vector3.Transform(Vector3.UnitY, place), Vector3.UnitY));
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, height / 2, 0), new Vector3(0.4f, 0.55f, 0.3f) * height));
    }

    /// <summary>All of them are exactly 1 high.</summary>
    static void Carve(MeshBuilder mesh, GraveKind kind, Vector3 color)
    {
        switch (kind)
        {
            case GraveKind.RoundTop:
                AddSlab(mesh, RoundTop(0.32f), depth: 0.13f, color);
                break;
            case GraveKind.Pointed:
                var arch = new GothicOpening(0, -0.2f, 0.28f, 1 - 0.28f * MathF.Sqrt(3));
                AddSlab(mesh, [.. arch.Outline(4)], depth: 0.13f, color);
                break;
            case GraveKind.Cross or GraveKind.RingCross:
                AddCross(mesh, color, hasRing: kind == GraveKind.RingCross);
                break;
            case GraveKind.Obelisk:
                mesh.Box(new(0, 0.05f, 0), new(0.38f, 0.30f, 0.38f), color * 0.92f);
                mesh.Box(new(0, 0.23f, 0), new(0.29f, 0.07f, 0.29f), color);
                // Four sides make a tube square.
                mesh.Tube(new(0, 0.25f, 0), new(0, 1, 0), 0.155f, 0.10f, 4, color);
                break;
        }
    }

    static void AddCross(MeshBuilder mesh, Vector3 color, bool hasRing)
    {
        const float arms = 0.72f;           // the height at which they are
        mesh.Box(new(0, 0, 0), new(0.36f, 0.22f, 0.24f), color * 0.9f);
        mesh.Box(new(0, 0.5f, 0), new(0.13f, 1, 0.10f), color);
        mesh.Box(new(0, arms, 0), new(0.52f, 0.13f, 0.095f), color * 1.04f);
        if (!hasRing) return;
        const int pieces = 16;
        for (int i = 0; i < pieces; i++)
        {
            Vector3 OnRing(int step)
            {
                float angle = step * MathF.Tau / pieces;
                return new Vector3(MathF.Cos(angle) * 0.19f, arms + MathF.Sin(angle) * 0.19f, 0);
            }
            mesh.Tube(OnRing(i), OnRing(i + 1), 0.030f, 0.030f, 4, color, caps: false);
        }
    }

    static Vector2[] RoundTop(float halfWidth)
    {
        const int steps = 8;
        float shoulder = 1 - halfWidth;
        var arc = Enumerable.Range(0, steps + 1).Select(i =>
        {
            float angle = MathF.PI * (1 - i / (float)steps);
            return new Vector2(MathF.Cos(angle) * halfWidth, shoulder + MathF.Sin(angle) * halfWidth);
        });
        return [new(-halfWidth, -0.2f), .. arc, new(halfWidth, -0.2f)];
    }

    /// <summary>Cuts a flat outline out of a thick plate: a front, a back, and an edge all around.</summary>
    static void AddSlab(MeshBuilder mesh, Vector2[] outline, float depth, Vector3 color)
    {
        Vector3 Front(Vector2 point) => new(point, depth / 2);
        Vector3 Back(Vector2 point) => new(point, -depth / 2);
        var middle = new Vector2(0, 0.4f);

        Vector3 ColorAt(Vector2 point) => Mix(color, Moss, 0.7f * SmoothStep(0.45f, 0, point.Y));
        for (int i = 0; i < outline.Length; i++)
        {
            var a = outline[i];
            var b = outline[(i + 1) % outline.Length];
            var (colorA, colorB) = (ColorAt(a), ColorAt(b));
            mesh.Tri(Front(middle), Front(a), Front(b), color, colorA, colorB);
            mesh.Tri(Back(middle), Back(a), Back(b), color, colorA, colorB);
            mesh.Quad(Front(a), Front(b), Back(b), Back(a), color * 1.08f);
        }
    }
}
