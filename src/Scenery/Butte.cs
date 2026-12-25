using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A table mountain of red sandstone, for the horizon. Wide ones are called mesas, narrow ones buttes, and one turns
/// into the other: the hard layer on top protects what lies under it, and when the edge breaks off, the wall behind it
/// is as steep as before. The rubble collects at the foot in a slope.
/// </summary>
public static class Butte
{
    const int Sides = 56;

    static readonly Vector3 Rubble = Hex(0x6E3436);
    static readonly Vector3 Sandstone = Hex(0x8E3E38);
    static readonly Vector3 DarkLayer = Hex(0x642C34);

    /// <summary>The outline from foot to top: height as a share of the whole, and width.</summary>
    static readonly (float Height, float Width)[] Profile =
    [
        (0, 1.75f), (0.16f, 1.42f), (0.36f, 1.10f), (0.38f, 1.00f), (0.55f, 0.985f), (0.57f, 0.955f),
        (0.78f, 0.94f), (0.80f, 0.91f), (0.97f, 0.90f), (1, 0.84f),
    ];

    /// <param name="radii">Half the width of the walls and half the depth, in meters.</param>
    /// <param name="ragged">How deep the walls are furrowed, as a share of the radius.</param>
    public static void Add(Stage stage, Vector3 at, Vector2 radii, float height, float ragged = 0.16f)
    {
        var mesh = stage.Solid;
        float character = stage.Between(0, 300);

        // Falling water cuts furrows straight down, so they are the same at every height and only fade in the rubble.
        Vector3 PointAt(int ring, int side)
        {
            var (share, width) = Profile[ring];
            float angle = side % Sides * MathF.Tau / Sides;
            var around = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            float broad = Noise(around.X * 2.1f + character, around.Y * 2.1f + 7) - 0.5f;
            float fine = Noise(around.X * 8 + character, around.Y * 8 + 40) - 0.5f;
            float furrow = (broad * 1.3f + fine) * ragged * (share < 0.3f ? 0.5f : 1);
            float unevenTop = share > 0.95f ? 0.05f * (Noise(around.X * 3 + character, around.Y * 3) - 0.5f) : 0;
            return at + new Vector3(
                around.X * radii.X * (width + furrow),
                height * (share + unevenTop),
                around.Y * radii.Y * (width + furrow));
        }

        for (int ring = 0; ring < Profile.Length - 1; ring++)
        {
            bool isRubble = Profile[ring + 1].Height < 0.37f;
            var color = isRubble ? Rubble : ring % 2 == 0 ? DarkLayer : Sandstone;
            for (int side = 0; side < Sides; side++)
            {
                mesh.Quad(PointAt(ring, side), PointAt(ring, side + 1), PointAt(ring + 1, side + 1),
                    PointAt(ring + 1, side), color.Jitter(stage.Rng, 0.07f));
            }
        }
        var top = at + new Vector3(0, height, 0);
        for (int side = 0; side < Sides; side++)
            mesh.Tri(top, PointAt(Profile.Length - 1, side), PointAt(Profile.Length - 1, side + 1), Sandstone);
    }
}
