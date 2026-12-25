using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A wooden jetty: posts in pairs, two long beams, and planks that have been through a few winters.</summary>
public static class Jetty
{
    const float PlankWidth = 0.26f;         // meters
    const float PostsEvery = 2.6f;
    const float UnderWater = 1.4f;

    /// <param name="from">The end on the shore, at the height of the planks.</param>
    /// <param name="to">The far end, at the same height.</param>
    public static void Add(Stage stage, Vector3 from, Vector3 to, float width, Vector3 wood, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        float length = Vector3.Distance(from, to);
        var ahead = (to - from) / length;
        var aside = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)) * (width / 2);
        var up = Vector3.UnitY;

        for (float along = PlankWidth / 2; along < length; along += PlankWidth)
        {
            // Nobody saws them all to the same length, and nails do not hold for ever.
            var middle = from + ahead * along + up * stage.Between(-0.012f, 0.012f);
            var half = aside * stage.Between(1.0f, 1.09f) + ahead * stage.Between(-0.02f, 0.02f);
            var edge = ahead * (PlankWidth * 0.46f);
            AddPlank(mesh, middle, half, edge, wood.Jitter(stage.Rng, 0.17f));
        }
        for (float along = PostsEvery; along < length + 0.1f; along += PostsEvery)
        {
            foreach (int side in new[] { -1, 1 })
            {
                var top = from + ahead * MathF.Min(along, length - 0.15f) + aside * (side * 1.02f);
                float sticksOut = along + PostsEvery > length ? 0.62f : 0.05f;     // the last pair is for mooring
                mesh.Tube(top - up * (from.Y + UnderWater), top + up * sticksOut, 0.10f, 0.09f, 8, wood * 0.62f);
                if (sticksOut > 0.5f) perches?.Add(new Perch(top + up * sticksOut, up));
            }
        }
        foreach (int side in new[] { -1, 1 })
        {
            var beam = aside * (side * 0.8f) - up * 0.13f;
            mesh.Tube(from + beam, to + beam, 0.07f, 0.07f, 5, wood * 0.55f);
        }

        if (perches == null) return;
        int number = 0;
        for (float along = 1.2f; along < length - 0.6f; along += 1.05f)
            perches.Add(new Perch(from + ahead * along + aside * (0.45f * (number++ % 2 * 2 - 1)) + up * 0.03f, up));
    }

    static void AddPlank(MeshBuilder mesh, Vector3 middle, Vector3 half, Vector3 edge, Vector3 color)
    {
        var thick = new Vector3(0, 0.055f, 0);
        mesh.Quad(middle - half - edge, middle + half - edge, middle + half + edge, middle - half + edge, color);
        foreach (int side in new[] { -1, 1 })       // the sawn ends, and the two long sides
        {
            var end = middle + half * side;
            mesh.Quad(end - edge, end + edge, end + edge - thick, end - edge - thick, color * 0.75f);
            var flank = middle + edge * side;
            mesh.Quad(flank - half, flank + half, flank + half - thick, flank - half - thick, color * 0.6f);
        }
    }
}
