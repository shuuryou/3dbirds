using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Foxgloves, delphiniums, lupins: whatever stands at the back of an English border and looks over the heads of the
/// others. A stem with bells all around it, large ones below and buds at the top.
/// </summary>
public static class FlowerSpire
{
    static readonly Vector3 Green = Hex(0x5E8840);

    /// <param name="height">In meters.</param>
    /// <param name="bells">Two triangles each.</param>
    public static void Add(Stage stage, Vector3 foot, float height, int bells, Vector3 petals)
    {
        var mesh = stage.Solid;
        var top = foot + new Vector3(stage.Between(-0.08f, 0.08f), height, stage.Between(-0.05f, 0.05f));
        // The foot stays where it is and the top bows: every corner has its own share of the wind.
        void AddCorner(Vector3 place, Vector3 normal, Vector3 color)
        {
            float up = (place.Y - foot.Y) / height;
            mesh.Raw(place, normal, color, new Vector2(1.6f * up * up, 0.05f));
        }
        void AddKite(Vector3 middle, Vector3 along, Vector3 across, Vector3 normal, Vector3 color)
        {
            AddCorner(middle - along, normal, color);
            AddCorner(middle + across, normal, color);
            AddCorner(middle + along, normal, color);
            AddCorner(middle - along, normal, color);
            AddCorner(middle + along, normal, color);
            AddCorner(middle - across, normal, color);
        }

        var side = new Vector3(0.018f, 0, 0);
        AddKite(Vector3.Lerp(foot, top, 0.5f), (top - foot) / 2, side, Vector3.UnitZ, Green);
        for (int i = 0; i < 5; i++)
        {
            float angle = stage.Between(0, MathF.Tau);
            var leaf = OnCircle(angle, height * 0.16f, height * 0.10f);
            AddKite(foot + leaf * 0.9f, leaf, OnCircle(angle + 1.57f, height * 0.05f),
                Vector3.Normalize(leaf + Vector3.UnitY), Green.Jitter(stage.Rng, 0.2f));
        }
        for (int i = 0; i < bells; i++)
        {
            float up = i / (float)bells;
            float size = height * 0.052f * (1.15f - 0.85f * up);
            var outward = OnCircle(i * 2.4f, 1);
            var middle = Vector3.Lerp(foot, top, 0.36f + 0.64f * up) + outward * size * 0.95f;
            var color = Mix(petals, Mix(petals, Green, 0.5f), SmoothStep(0.7f, 1, up)).Jitter(stage.Rng, 0.14f);
            AddKite(middle, new Vector3(outward.X * 0.4f, -1, outward.Z * 0.4f) * size,
                OnCircle(i * 2.4f + 1.57f, size * 0.85f), outward, color);
        }
    }
}
