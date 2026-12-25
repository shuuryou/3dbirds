using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos.People;

/// <summary>
/// A knitted scarf with stripes, once around the neck, with both ends hanging down in front. It fits anybody who has a
/// neck: she wears one, and so does somebody a good deal smaller.
/// </summary>
static class WoollyScarf
{
    /// <param name="middle">The middle of the neck.</param>
    /// <param name="radius">From there to the middle of the wool.</param>
    /// <param name="thickness">Half of what a grandmother would call thick.</param>
    /// <param name="ends">How long the two ends are, as a share of the usual length.</param>
    public static void Add(MeshBuilder mesh, Vector3 middle, float radius, float thickness, Vector3 wool,
        Vector3 stripe, float ends = 1)
    {
        const int points = 8;
        // Lower in front than at the back, as anything around a neck is.
        Vector3 Around(int i)
        {
            float angle = i * MathF.Tau / points + MathF.PI / 2;
            return middle + Mathematics.OnCircle(angle, radius, y: -0.18f * radius * MathF.Sin(angle));
        }
        var loop = Enumerable.Range(0, points + 1).Select(Around).ToArray();
        var radii = Enumerable.Repeat(new Vector2(thickness, thickness * 0.78f), points + 1).ToArray();
        mesh.AddLoft(loop, radii, sides: 8, sideways: Vector3.UnitY, (along, _) => Knit(along * 9));

        // The knot, and what is left over.
        var knot = middle + new Vector3(radius * 0.25f, -radius * 0.35f, radius * 1.18f);
        mesh.Ball(knot, new Vector3(1.0f, 0.95f, 0.75f) * thickness, detail: 1, wool);
        float length = radius * 2.1f * ends;
        AddEnd(new(-0.26f, -1, 0.50f), length);
        AddEnd(new(0.36f, -1, 0.50f), length * 0.8f);

        void AddEnd(Vector3 direction, float reach)
        {
            var tip = knot + direction * reach;
            mesh.AddLoft([knot, Vector3.Lerp(knot, tip, 0.5f) + new Vector3(0, 0, thickness * 0.25f), tip],
                [new Vector2(0.75f, 0.42f) * thickness, new Vector2(1.0f, 0.36f) * thickness,
                    new Vector2(1.1f, 0.34f) * thickness],
                sides: 8, Vector3.UnitX, (along, _) => Knit(along * 5));
        }

        Vector3 Knit(float row) => row % 1 < 0.36f ? stripe : wool;
    }
}
