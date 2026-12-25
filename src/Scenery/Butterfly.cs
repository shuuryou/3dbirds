using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A morpho butterfly, blue as a gas flame above and brown below, so it seems to switch itself on and off as it flaps.
/// Two props that share one path: a left wing and a right wing.
/// </summary>
public static class Butterfly
{
    static readonly Vector3 Blue = Hex(0x2C86EE);
    static readonly Vector3 Edge = Hex(0x14161E);

    /// <param name="center">It never strays more than <paramref name="range"/> meters from here.</param>
    /// <param name="size">Length of one wing in meters.</param>
    public static void Add(Stage stage, Vector3 center, Vector3 range, float size)
    {
        float start = stage.Between(0, 100);

        // Three waves that never come out even, plus a flutter on top: aimless enough for a butterfly.
        Vector3 PathAt(float time) => center + range * new Vector3(
            MathF.Sin(time * 0.23f + start),
            MathF.Sin(time * 0.61f + start * 2) * 0.7f + MathF.Sin(time * 5.1f) * 0.10f,
            MathF.Cos(time * 0.31f + start));

        foreach (int side in new[] { -1, 1 })
        {
            stage.Props.Add(new Prop(CutWing(side, size), time =>
            {
                var ahead = PathAt(time + 0.1f) - PathAt(time - 0.1f);
                float beat = time * 11 + start;
                float lift = 0.35f + 0.85f * MathF.Sin(beat);
                return Matrix4x4.CreateRotationZ(side * lift)
                    * Matrix4x4.CreateRotationX(-0.45f)
                    * Matrix4x4.CreateRotationY(MathF.Atan2(ahead.X, ahead.Z))
                    * Matrix4x4.CreateTranslation(PathAt(time));
            }));
        }
    }

    static MeshBuilder CutWing(int side, float size)
    {
        var mesh = new MeshBuilder { Glow = 0.25f };
        Vector2[] outline =         // (sideways, forward), from the shoulder around the front wing to the hind wing
        [
            new(0.45f, 0.42f), new(0.95f, 0.62f), new(1.00f, 0.38f), new(0.78f, 0.05f), new(0.80f, -0.30f),
            new(0.52f, -0.62f), new(0.15f, -0.45f),
        ];
        for (int i = 1; i < outline.Length; i++)
        {
            var from = new Vector3(outline[i - 1].X * side, 0, outline[i - 1].Y) * size;
            var to = new Vector3(outline[i].X * side, 0, outline[i].Y) * size;
            mesh.Tri(Vector3.Zero, from * 0.82f, to * 0.82f, Blue);
            mesh.Quad(from * 0.82f, to * 0.82f, to, from, Edge);
        }
        return mesh;
    }
}
