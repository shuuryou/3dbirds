using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Sculpture;

namespace Birds3D.Scenes.Antarctica;

/// <summary>
/// Three ways for ice to stand in the sea. Each is one formula that answers how deep below the surface a point lies.
/// </summary>
static class Icebergs
{
    const float Keel = -1.5f;               // meters; nobody sees the other nine tenths

    /// <summary>
    /// An old one that has turned over and melted into a gate. A block with a slanting top, minus an oval tunnel.
    /// </summary>
    /// <param name="at">(X, Z) of the middle.</param>
    /// <param name="size">1 is about 20 meters long and 9 high.</param>
    public static void AddArch(Stage stage, Vector2 at, float size)
    {
        float Depth(Vector3 world)
        {
            var place = (world - new Vector3(at.X, 0, at.Y)) / size;
            // Everything leans a little, because it no longer floats as it was born.
            float x = place.X + 0.10f * place.Y;
            float grooves = 0.55f * (Noise(x * 0.9f + 4, place.Y * 0.35f) - 0.5f)
                + 0.25f * (Noise(place.Z * 1.3f, x * 1.3f) - 0.5f);

            float summit = 9.2f - 0.055f * (x + 7) * (x + 7);                       // highest near the left end
            float shoulder = 3.2f - 0.12f * x + 2.2f * SmoothStep(9.5f, 5, x);
            float top = SoftMax(summit * SmoothStep(5.5f, 1.5f, x), shoulder, 1.2f) - place.Y;
            float outline = (1 - new Vector2(x / 10.5f, place.Z / 4.6f).Length()) * 4.6f;
            float tunnel = (new Vector2((x + 1.2f) / 3.9f, (place.Y + 0.3f) / 5.6f).Length() - 1) * 3.9f;
            float notch = 0.5f * MathF.Exp(-MathF.Pow((place.Y - 0.35f) / 0.4f, 2));        // eaten by the waves
            float block = SoftMin(top, outline, 1.0f) + grooves - notch;
            return SoftMin(block, tunnel + 0.6f * grooves, 0.7f) * size;
        }

        var reach = new Vector3(12, 0, 6) * size;
        var middle = new Vector3(at.X, 0, at.Y);
        Ice.Add(stage, Depth, middle - reach + new Vector3(0, Keel, 0), middle + reach + new Vector3(0, 11 * size, 0),
            cell: 0.42f * size, age: 0.55f);
    }

    /// <summary>A tabular berg: a piece of ice shelf, flat as it has been for ten thousand years.</summary>
    /// <param name="half">Half the length and half the depth, in meters.</param>
    public static void AddTable(Stage stage, Vector2 at, Vector2 half, float height, float cell)
    {
        // Meters behind the walls. They broke off in great slabs, so they go in and out like the edge of a torn piece
        // of bread.
        float BehindWall(float x, float z)
        {
            float slabs = 6.0f * (Noise(x * 0.075f + 8, z * 0.10f) - 0.5f)
                + 1.8f * MathF.Abs(2 * Noise(x * 0.23f, z * 0.23f + 5) - 1);
            return MathF.Min(half.X - MathF.Abs(x), half.Y - MathF.Abs(z)) + slabs;
        }

        float Depth(Vector3 place)
        {
            float x = place.X - at.X;
            float z = place.Z - at.Y;
            float wall = BehindWall(x, z);
            float layers = 0.16f * MathF.Sin(place.Y * 1.7f + 0.08f * x);           // one per snowy winter
            float cave = MathF.Min(Cave(x, place.Y, -0.30f * half.X, 4.6f, 7),
                Cave(x, place.Y, 0.36f * half.X, 3.4f, 5));
            float hollow = MathF.Max(cave, half.Y - 7 - z);                         // they do not go in very far
            float top = height + 0.8f * (Noise(x * 0.05f, z * 0.08f) - 0.5f) - place.Y;
            return SoftMin(SoftMin(top, wall + layers, 0.6f), hollow, 0.5f);
        }

        // The further into a cave, the darker.
        float InTheDark(Vector3 place) => 2.2f * MathF.Max(BehindWall(place.X - at.X, place.Z - at.Y) - 1, 0);

        var reach = new Vector3(half.X + 5, 0, half.Y + 5);
        var middle = new Vector3(at.X, 0, at.Y);
        Ice.Add(stage, Depth, middle - reach + new Vector3(0, Keel, 0),
            middle + reach + new Vector3(0, height + 2, 0), cell,
            age: 0.22f, inTheDark: InTheDark);
    }

    /// <summary>Meters outside a round-topped cave in a cliff.</summary>
    static float Cave(float x, float y, float middle, float halfWidth, float height) =>
        (new Vector2((x - middle) / halfWidth, y / height).Length() - 1) * halfWidth;

    /// <summary>
    /// The end of a glacier. The ice comes down from the mountains, cracks as it bends over the edge, and falls into
    /// the sea piece by piece.
    /// </summary>
    public static void AddGlacierFront(Stage stage, float left, float right, float z, float height, float cell)
    {
        float Depth(Vector3 place)
        {
            float edge = z + 9 * (Noise(place.X * 0.035f + 2, 1) - 0.5f) + 4 * (Noise(place.X * 0.16f, 4) - 0.5f)
                + 1.6f * (Noise(place.X * 0.55f, place.Y * 0.2f) - 0.5f);
            float wall = edge - place.Z - 0.10f * place.Y;
            float back = edge - place.Z;
            // Towers near the edge, smooth ice further up.
            float towers = 5.5f * (Noise(place.X * 0.30f, place.Z * 0.24f + 3) - 0.62f) * SmoothStep(26, 2, back);
            float top = height + 0.18f * back + towers - place.Y;
            float ends = MathF.Min(place.X - left, right - place.X) + 3 * (Noise(place.Z * 0.2f, 7) - 0.5f);
            return SoftMin(SoftMin(top, wall, 0.8f), ends, 2);
        }

        Ice.Add(stage, Depth, new(left - 3, Keel, z - 34), new(right + 3, height + 12, z + 9), cell, age: 0.4f);
    }
}
