using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Each blossom cluster uses two triangles. Normals follow the rounded canopy so neighboring clusters share a
/// continuous lighting gradient regardless of triangle orientation.
/// </summary>
public static class Blossom
{
    /// <summary>From the palest to the deepest. A bud is much darker than the flower that comes out of it.</summary>
    static readonly Vector3[] Pinks =
        [Hex(0xF4C9D6), Hex(0xEFB2C5), Hex(0xEA9DB6), Hex(0xE286A5), Hex(0xD26C90)];

    /// <summary>The same colors, for petals that have come loose.</summary>
    public static Vector3[] PetalColors => [Hex(0xF9D6E0), Hex(0xF5BFD0), Hex(0xF1A9C0)];

    /// <param name="outward">Roughly away from the middle of the crown; any length.</param>
    /// <param name="depth">0 for the palest flowers, 1 for the deepest pink.</param>
    /// <param name="colors">Other colors, from pale to deep: a maple in autumn is made in just the same way.</param>
    public static void AddTuft(Stage stage, Vector3 at, float size, Vector3 outward, float depth, float sway,
        Vector3[]? colors = null)
    {
        colors ??= Pinks;
        var rng = stage.Rng;
        var normal = Vector3.Normalize(Vector3.Normalize(outward) + RandomDirection(rng) * 0.45f);
        var along = Vector3.Normalize(RandomDirection(rng)) * size;
        var across = Vector3.Normalize(Vector3.Cross(along, RandomDirection(rng) + normal)) * size * 0.72f;
        float place = Math.Clamp(depth + (rng.NextSingle() - 0.5f) * 0.6f, 0, 1) * (colors.Length - 1);
        var color = colors[(int)MathF.Round(place)].Jitter(rng, 0.05f);
        // A petal is so thin that it glows when the sun is behind it.
        var extra = new Vector2(sway, 0.07f);

        var mesh = stage.Solid;
        mesh.Raw(at - along, normal, color, extra);
        mesh.Raw(at + across, normal, color, extra);
        mesh.Raw(at + along, normal, color, extra);
        mesh.Raw(at - along, normal, color, extra);
        mesh.Raw(at + along, normal, color, extra);
        mesh.Raw(at - across, normal, color, extra);
    }

    /// <summary>A round cloud of tufts, thickest near its surface, where the sun is.</summary>
    /// <param name="crown">The middle of the whole tree, from which the light is worked out.</param>
    public static void AddCloud(Stage stage, Vector3 center, Vector3 radii, int tufts, float size, Vector3 crown,
        float depth, Vector3[]? colors = null)
    {
        for (int i = 0; i < tufts; i++)
        {
            var direction = Vector3.Normalize(RandomDirection(stage.Rng));
            var spot = center + direction * radii * MathF.Sqrt(stage.Between(0.25f, 1));
            var outward = direction + Vector3.Normalize(spot - crown) + new Vector3(0, 0.3f, 0);
            float shade = depth - 0.25f * direction.Y;
            AddTuft(stage, spot, size * stage.Between(0.7f, 1.3f), outward, shade, sway: 0.5f, colors);
        }
    }

    static Vector3 RandomDirection(Random rng) =>
        new Vector3(rng.NextSingle(), rng.NextSingle(), rng.NextSingle()) * 2 - Vector3.One + new Vector3(1e-4f);

    /// <summary>What lies under the trees: single petals, a few centimeters each, flat on the ground.</summary>
    /// <param name="place">Asked for every petal: where, as (x, z).</param>
    public static void Strew(Stage stage, int count, Func<Vector2> place, float height = 0.012f)
    {
        for (int i = 0; i < count; i++)
        {
            var spot = place();
            AddPetal(stage.Solid, stage.OnGround(spot.X, spot.Y) + new Vector3(0, height, 0), stage.Rng);
        }
    }

    public static void AddPetal(MeshBuilder mesh, Vector3 at, Random rng)
    {
        float angle = rng.NextSingle() * MathF.Tau;
        float size = 0.045f + 0.04f * rng.NextSingle();
        var along = Mathematics.OnCircle(angle, size);
        var across = Mathematics.OnCircle(angle + MathF.Tau / 4, size * 0.6f);
        var color = Pinks[rng.Next(3)];
        var extra = new Vector2(0, 0.08f);
        foreach (var corner in new[] { at - along, at + across, at + along, at - along, at + along, at - across })
            mesh.Raw(corner, Vector3.UnitY, color, extra);
    }
}
