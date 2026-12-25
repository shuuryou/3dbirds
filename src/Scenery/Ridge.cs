using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Scenery;

/// <summary>A rolling line of far hills or woods across the whole view, like a painted backdrop.</summary>
public static class Ridge
{
    const int Steps = 120;
    const float Bottom = -6;        // meters; well below the ground, so no gap can show

    /// <summary>
    /// One normal for the whole ridge: at this distance separate facets would only show up as stripes.
    /// </summary>
    static readonly Vector3 Facing = Vector3.Normalize(new Vector3(0, 0.55f, 0.83f));

    /// <param name="z">Distance; the further away, the wider the ridge has to be.</param>
    /// <param name="vary">How much the height goes up and down, in meters.</param>
    /// <param name="scale">Small for long gentle hills, larger for the ragged edge of a wood.</param>
    /// <param name="top">Color along the crest, if it differs from the foot.</param>
    public static void Add(Stage stage, float z, float height, float vary, float scale, Vector3 color,
        Vector3? top = null)
    {
        float offset = stage.Between(0, 500);
        float halfWidth = 60 - z * 1.1f;
        var crestColor = top ?? color;

        float Crest(int step)
        {
            float broad = Noise(step * scale + offset, z) * 2 - 1;
            float fine = Noise(step * scale * 4 + offset, z + 9) * 2 - 1;
            return height + vary * broad + vary * 0.4f * fine;
        }

        void AddCorner(Vector3 position, Vector3 shade) => stage.Solid.Raw(position, Facing, shade, default);

        for (int i = 0; i < Steps; i++)
        {
            float left = -halfWidth + 2 * halfWidth * i / Steps;
            float right = -halfWidth + 2 * halfWidth * (i + 1) / Steps;
            var footLeft = new Vector3(left, Bottom, z + 9);
            var footRight = new Vector3(right, Bottom, z + 9);
            var crestRight = new Vector3(right, Crest(i + 1), z);
            var crestLeft = new Vector3(left, Crest(i), z);

            AddCorner(footLeft, color);
            AddCorner(footRight, color);
            AddCorner(crestRight, crestColor);

            AddCorner(footLeft, color);
            AddCorner(crestRight, crestColor);
            AddCorner(crestLeft, crestColor);
        }
    }
}
