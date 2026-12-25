using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A rosette of stiff, pointed leaves. It saves up for thirty years, flowers once, and that was
/// that.</summary>
public static class Agave
{
    static readonly Vector3 Leaf = Hex(0x6F9088);
    static readonly Vector3 Edge = Hex(0xB9C3A0);

    /// <param name="radius">Length of the longest leaves in meters.</param>
    public static void Add(Stage stage, Vector3 at, float radius)
    {
        const int rings = 4;
        for (int ring = 0; ring < rings; ring++)
        {
            float outer = 1 - ring / (float)rings;              // 1 is the lowest ring, which lies flattest
            int leaves = 7 + (int)(outer * 5);
            for (int i = 0; i < leaves; i++)
            {
                float angle = (i + 0.5f * (ring % 2) + stage.Between(-0.15f, 0.15f)) * MathF.Tau / leaves;
                float rise = 1.25f - 0.95f * outer;             // radians above the ground
                AddLeaf(stage, at, angle, rise, radius * (0.62f + 0.38f * outer) * stage.Between(0.88f, 1.08f));
            }
        }
    }

    /// <summary>A gutter of four triangles that leads the rare rain to the root, and a sharp point.</summary>
    static void AddLeaf(Stage stage, Vector3 root, float angle, float rise, float length)
    {
        var outward = Mathematics.OnCircle(angle, 1);
        var across = new Vector3(-outward.Z, 0, outward.X);
        var direction = outward * MathF.Cos(rise) + Vector3.UnitY * MathF.Sin(rise);
        var up = Vector3.Cross(across, direction);
        if (up.Y < 0) up = -up;
        float halfWidth = length * 0.11f;
        var widest = root + direction * length * 0.42f;
        var tip = root + direction * length + Vector3.UnitY * length * 0.10f;
        var color = Leaf.Jitter(stage.Rng, 0.15f);
        foreach (int side in new[] { -1, 1 })
        {
            var edge = widest + across * (halfWidth * side) + up * halfWidth * 0.55f;
            stage.Solid.Tri(root, widest, edge, color * 0.7f, color * 0.85f, Edge);
            stage.Solid.Tri(widest, tip, edge, color * 0.85f, Edge, Edge);
        }
    }
}
