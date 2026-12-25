using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A heap of dark leaves with roses on it, for close by. Leaves as in <see cref="Blossom"/>.</summary>
public static class RoseBush
{
    static readonly Vector3[] Leaves = [Hex(0x6F9440), Hex(0x587E38), Hex(0x456A32), Hex(0x35552A)];

    /// <param name="size">Half its width, and half its height, in meters.</param>
    /// <param name="roses">32 triangles each.</param>
    public static void Add(Stage stage, Vector3 foot, Vector2 size, int leaves, int roses, Vector3 petals)
    {
        var center = foot + new Vector3(0, size.Y * 0.95f, 0);
        var radii = new Vector3(size.X, size.Y, size.X * 0.8f);
        stage.Solid.Blob(center, radii * 0.8f, detail: 1, lumpiness: 0.25f, stage.Rng.Next(), _ => Leaves[3]);
        Blossom.AddCloud(stage, center, radii, leaves, size: 0.13f, center, depth: 0.4f, Leaves);
        for (int i = 0; i < roses; i++)
        {
            var direction = Vector3.Normalize(
                new Vector3(stage.Between(-1, 1), stage.Between(-0.3f, 1), stage.Between(-0.3f, 1)));
            AddRose(stage, center + direction * radii * 1.05f, direction, stage.Between(0.075f, 0.11f), petals);
        }
    }

    /// <summary>A ball in a saucer: that is a rose, from two steps away.</summary>
    public static void AddRose(Stage stage, Vector3 at, Vector3 outward, float radius, Vector3 petals)
    {
        var mesh = stage.Solid;
        var color = petals.Jitter(stage.Rng, 0.12f);
        mesh.Tube(at - outward * radius * 0.4f, at + outward * radius * 0.25f, radius * 0.4f, radius * 1.15f, 6, color,
            caps: false);
        mesh.Ball(at + outward * radius * 0.15f, new(radius * 0.72f), detail: 0, color * 0.86f);
    }
}
