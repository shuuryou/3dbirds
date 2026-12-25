using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Scenery;

/// <summary>
/// A hill of rain forest seen from afar, where all that shows is one crown beside the other, like broccoli. No trees
/// are planted here: it is a single bumpy cloth over the hill.
/// </summary>
public static class Canopy
{
    /// <param name="at">The foot of the hill, in the middle and at the front. The land may rise below it.</param>
    /// <param name="size">Half the width, the height and the depth in meters.</param>
    /// <param name="crown">Width of one crown in meters. It takes about three columns to draw one.</param>
    public static void Add(Stage stage, Vector3 at, Vector3 size, float crown, Vector3 dark, Vector3 light,
        int columns = 150, int rows = 14)
    {
        float seed = stage.Between(0, 300);

        float Dome(float x, float z) => DomeAt((x + seed) / crown, z / crown);

        // The front edge is tucked into the ground, or one could look in under the cloth.
        float tuckedIn = crown * 0.6f + 1.5f;
        float firstRows = 3 * size.Z / rows;

        stage.Solid.AddSurface(columns, rows,
            (u, v) =>
            {
                float across = u * 2 - 1;
                float x = across * size.X;
                float back = (1 - v) * size.Z;                  // the crest is at the back, the foot in front
                float broad = 0.62f + 0.55f * Noise(x / size.X * 3.1f + seed, 4.7f);
                float hill = size.Y * broad * MathF.Pow(1 - v, 0.65f) * SmoothStep(1.02f, 0.72f, MathF.Abs(across));
                var ground = stage.OnGround(at.X + x, at.Z - back);
                float tuck = tuckedIn * SmoothStep(firstRows, 0, back);
                return ground + new Vector3(0, hill + Dome(x, back) * crown * 0.6f - tuck, 0);
            },
            (u, v, _) =>
            {
                float x = (u * 2 - 1) * size.X;
                float back = (1 - v) * size.Z;
                float tree = Noise(MathF.Floor((x + seed) / crown) * 7.3f, MathF.Floor(back / crown) * 3.1f);
                float dome = Dome(x, back);
                return Vector3.Lerp(dark, light, dome * dome * (0.45f + 0.75f * tree));
            });
    }

    /// <summary>
    /// Every square of a grid gets one tree, somewhere inside it. The height at a point depends on the distance to the
    /// nearest tree: 1 on top of a crown, 0 in the gap between two. This is called cellular noise, and it is also good
    /// for cobblestones, scales and cracked mud.
    /// </summary>
    static float DomeAt(float x, float y)
    {
        int column = (int)MathF.Floor(x);
        int row = (int)MathF.Floor(y);
        float nearest = 2;
        for (int i = column - 1; i <= column + 1; i++)
        {
            for (int j = row - 1; j <= row + 1; j++)
            {
                var tree = new Vector2(i + Noise(i * 5.1f + 0.5f, j * 3.7f), j + Noise(i * 2.3f, j * 6.1f + 0.5f));
                nearest = MathF.Min(nearest, Vector2.Distance(tree, new(x, y)));
            }
        }
        return MathF.Sqrt(MathF.Max(1 - 1.9f * nearest * nearest, 0));
    }
}
