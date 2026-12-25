using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The flower of a horse chestnut, which everybody calls a candle: a slender upright spike of small creamy blossoms. It
/// stands in the middle of a leaf with seven fingers, at the end of a twig.
/// </summary>
public static class ChestnutFlower
{
    const int Whorls = 7;                   // rings of blossom, one above the other
    const float StalkShare = 0.16f;         // of its height is a bare stalk, before the first blossom

    static readonly Vector3 Cream = Hex(0xFCF0CC);
    static readonly Vector3 Blush = Hex(0xF6CDBC);
    static readonly Vector3 Stalk = Hex(0x8FA655);
    static readonly Vector3 Twig = Hex(0x5E5148);

    /// <param name="root">The end of the twig, just outside the leaves.</param>
    /// <param name="outward">Away from the middle of the crown. The candle itself stands upright.</param>
    /// <param name="tall">In meters.</param>
    /// <param name="blush">How pink the blossoms are, 0..1.</param>
    public static void Add(MeshBuilder mesh, Vector3 root, Vector3 outward, float tall, float blush, Vector3 leaf)
    {
        mesh.Sway = 0.4f;
        mesh.Tube(root - outward * tall * 1.8f, root, tall * 0.045f, tall * 0.03f, 4, Twig, caps: false);
        AddLeaf(mesh, root, Vector3.Normalize(outward + Vector3.UnitY), tall * 0.80f, leaf);

        var bottom = root + new Vector3(0, tall * StalkShare, 0);
        mesh.Tube(root, bottom, tall * 0.03f, tall * 0.03f, 4, Stalk, caps: false);
        mesh.Glow = 0.12f;
        var color = Mix(Cream, Blush, blush);
        for (int whorl = 0; whorl < Whorls; whorl++)
            AddWhorl(mesh, root, tall, whorl, color);
        mesh.Sway = 0;
        mesh.Glow = 0;
    }

    /// <summary>Half the width of the candle: round at the bottom, slender toward the top.</summary>
    /// <param name="t">0 at the first blossoms, 1 at the tip.</param>
    static float Width(float t) => 0.155f * MathF.Pow(MathF.Max(1 - t, 0), 0.4f) * MathF.Min(1, 0.65f + 1.6f * t);

    static void AddWhorl(MeshBuilder mesh, Vector3 root, float tall, int whorl, Vector3 color)
    {
        const int blossoms = 6;
        float low = whorl / (float)Whorls;
        float high = (whorl + 1f) / Whorls;
        Vector3 Axis(float t) => root + new Vector3(0, tall * float.Lerp(StalkShare, 1, t), 0);

        // The heart of the spike, so that nobody looks through it.
        mesh.Tube(Axis(low), Axis(high), tall * Width(low) * 0.8f, tall * Width(high) * 0.8f, blossoms, color * 0.88f,
            caps: whorl == 0);

        // Every blossom is a kite of two triangles that leans outward. Each ring sits in the gaps of the one below.
        float size = tall * (0.088f - 0.030f * low);
        for (int i = 0; i < blossoms; i++)
        {
            float angle = (i + whorl % 2 * 0.5f) * MathF.Tau / blossoms;
            var outward = Mathematics.OnCircle(angle, 1);
            var sideways = Mathematics.OnCircle(angle + MathF.Tau / 4, size * 0.85f);
            var middle = Axis((low + high) / 2) + outward * tall * Width((low + high) / 2) * 1.02f;
            var up = new Vector3(0, size, 0) + outward * size * 0.12f;
            // As with all leaves here, the light falls on it as on the spike as a whole. See Blossom.
            var normal = Vector3.Normalize(outward + new Vector3(0, 0.45f, 0));
            AddKite(mesh, middle - up, middle - sideways, middle + up, middle + sideways, normal,
                color * (0.94f + 0.06f * (i % 2)));
        }
    }

    /// <summary>Seven narrow leaves from one point, like the fingers of a hand, widest near their tips.</summary>
    /// <param name="facing">The direction of its upper side; the length is 1.</param>
    /// <param name="size">Length of one finger in meters.</param>
    public static void AddLeaf(MeshBuilder mesh, Vector3 at, Vector3 facing, float size, Vector3 color)
    {
        const int fingers = 7;
        var helper = MathF.Abs(facing.X) > 0.8f ? Vector3.UnitZ : Vector3.UnitX;
        var right = Vector3.Normalize(Vector3.Cross(helper, facing));
        var ahead = Vector3.Cross(facing, right);
        for (int i = 0; i < fingers; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / fingers);
            // They hang a little, or it would be a star.
            var along = (right * cos + ahead * sin - facing * 0.30f) * size * (0.85f + 0.15f * (i % 2));
            var across = (ahead * cos - right * sin) * size * 0.20f;
            var widest = at + along * 0.62f + facing * size * 0.08f;
            AddKite(mesh, at, widest - across, at + along, widest + across, facing, color * (0.92f + 0.08f * (i % 3)));
        }
    }

    static void AddKite(MeshBuilder mesh, Vector3 bottom, Vector3 left, Vector3 top, Vector3 right, Vector3 normal,
        Vector3 color)
    {
        var extra = new Vector2(mesh.Sway, mesh.Glow);
        var direction = mesh.ToWorldNormal(normal);
        foreach (var corner in new[] { bottom, left, top, bottom, top, right })
            mesh.Raw(mesh.ToWorld(corner), direction, color, extra);
    }
}
