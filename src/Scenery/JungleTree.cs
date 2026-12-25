using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The trees between the giants: a pale, bare trunk that hurries to the light, and a crown on top of it. A heap of
/// leaves is a dark, lumpy ball with loose leaves stuck all over it. The ball fills it cheaply; the leaves give it an
/// edge and catch the sun, each at its own angle.
/// </summary>
public static class JungleTree
{
    static readonly Vector3 Bark = Hex(0x7C7262);

    /// <summary>The many greens of a forest where no two neighbors are of the same species.</summary>
    public static readonly Vector3[] Greens =
    [
        Hex(0x2F6B2C), Hex(0x3E7D2E), Hex(0x5B8F34), Hex(0x2A5E3A), Hex(0x7A9C3A), Hex(0x24542E), Hex(0x477F3E),
    ];

    /// <param name="spread">Radius of the crown in meters.</param>
    /// <param name="heaps">Balls of leaves in the crown.</param>
    /// <param name="leavesPerHeap">Two triangles each.</param>
    /// <param name="ballDetail">1 for nearby; 0 in the distance costs a quarter.</param>
    public static void Add(Stage stage, Vector3 at, float height, float spread, int heaps, int leavesPerHeap,
        float leafSize = 0.5f, int ballDetail = 1)
    {
        var tone = Greens[stage.Rng.Next(Greens.Length)].Jitter(stage.Rng, 0.10f);
        var bend = new Vector3(stage.Between(-0.5f, 0.5f), 0, 0);
        stage.Solid.Tube(at - new Vector3(0, 0.5f, 0), at + bend + new Vector3(0, height * 0.8f, 0), height * 0.022f,
            height * 0.012f, 6, Bark.Jitter(stage.Rng, 0.15f), caps: false);
        for (int i = 0; i < heaps; i++)
        {
            float down = (i + 0.3f) / heaps;                    // 0 at the top, 1 at the lowest leaves
            float level = height * (0.95f - 0.50f * down);
            // Narrow on top, widest at two thirds, like an egg on its blunt end.
            float fromTrunk = spread * 0.72f * MathF.Sin(MathF.PI * MathF.Pow(down, 0.8f) * 0.85f);
            var center = at + bend + OnCircle(i * 2.4f, fromTrunk, level);
            var radii = new Vector3(1, 0.74f, 1) * spread * stage.Between(0.40f, 0.58f);
            AddHeap(stage, center, radii, tone, leavesPerHeap, leafSize, ballDetail);
        }
    }

    /// <summary>Bushes, seedlings and climbers in one: whatever closes the gaps at the edge of a forest.</summary>
    public static void AddThicket(Stage stage, Vector3 at, float size, int leaves, float leafSize, int ballDetail = 1)
    {
        var tone = Greens[stage.Rng.Next(Greens.Length)].Jitter(stage.Rng, 0.12f);
        var radii = new Vector3(1.25f, stage.Between(0.7f, 1.1f), 1) * size;
        AddHeap(stage, at + new Vector3(0, radii.Y * 0.45f, 0), radii, tone, leaves, leafSize, ballDetail);
    }

    public static void AddHeap(Stage stage, Vector3 center, Vector3 radii, Vector3 tone, int leaves, float leafSize,
        int ballDetail = 1)
    {
        var rng = stage.Rng;
        var mesh = stage.Solid;
        mesh.Sway = 0.3f;
        mesh.Blob(center, radii, ballDetail, lumpiness: 0.16f, rng.Next(),
            direction => tone * (0.52f + 0.20f * direction.Y));
        for (int i = 0; i < leaves; i++)
        {
            // Mostly on top and in front. Nobody will ever look at the back.
            var outward = Vector3.Normalize(new Vector3(
                stage.Between(-1, 1), stage.Between(-0.45f, 1), stage.Between(-0.5f, 1)));
            var root = center + outward * radii * 0.97f;
            var hang = new Vector3(
                stage.Between(-0.5f, 0.5f), stage.Between(-0.75f, 0.15f), stage.Between(-0.1f, 0.6f));
            var along = Vector3.Normalize(outward * 0.7f + hang) * leafSize * stage.Between(0.7f, 1.3f);
            var across = Vector3.Normalize(Vector3.Cross(along, new Vector3(0.2f, 1, 0.4f))) * leafSize * 0.24f;
            var shade = (tone * (0.98f + 0.34f * outward.Y)).Jitter(rng, 0.16f);
            var middle = root + along * 0.45f;
            mesh.Tri(root, middle - across, root + along, shade);
            mesh.Tri(root, middle + across, root + along, shade * 1.12f);
        }
        mesh.Sway = 0;
    }
}
