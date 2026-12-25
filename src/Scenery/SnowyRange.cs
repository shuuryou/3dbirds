using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// High mountains in thin, clean air. Nobody says where the rock is; the shape of the mountain does. Snow slides off
/// what is steep and is blown off the ridges, and it stays on gentle slopes and fills the gullies.
/// </summary>
public static class SnowyRange
{
    const int Layers = 4;

    static readonly Vector3 Rock = Hex(0x33363F);
    static readonly Vector3 Snow = Hex(0xE8EEF8);

    /// <summary>A corner of the grid.</summary>
    /// <param name="Normal">Averaged over the slopes around it, for the soft shading of snow.</param>
    /// <param name="Cover">Above 0 it lies under snow, below 0 it is bare. The snow line runs where it is 0.</param>
    readonly record struct Corner(Vector3 Position, Vector3 Normal, float Cover);

    /// <param name="skyline">Height of the crest in meters at a place from 0 (left) to 1 (right).</param>
    /// <param name="z">Of the foot; the range runs back from there.</param>
    /// <param name="depth">From the foot to the crest, in meters.</param>
    /// <param name="columns">Of the grid. A quarter as many rows will do.</param>
    public static void Add(Stage stage, float left, float right, float z, float depth, Func<float, float> skyline,
        int columns = 150)
    {
        int rows = columns / 4;
        float seed = stage.Between(0, 100);

        Vector3 Point(int column, int row)
        {
            float u = column / (float)columns;
            float back = row / (float)rows;                                 // 0 at the foot, 1 on the crest
            float x = float.Lerp(left, right, u);
            float wide = skyline(u) * MathF.Pow(back, 1.25f);
            // At the foot everything is buried under snow and ice; the crags begin further up.
            float crags = Crags(x / depth * 2.6f + seed, back * 2.4f) - 0.45f;
            float height = wide * (1 + 0.95f * crags * SmoothStep(0.08f, 0.5f, back));
            float zigzag = 0.10f * depth * (Noise(x / depth * 5 + seed, 3) - 0.5f);
            return new Vector3(x, height - 1, z - depth * back + zigzag);
        }

        var corners = new Corner[columns + 1, rows + 1];
        for (int column = 0; column <= columns; column++)
        {
            for (int row = 0; row <= rows; row++)
                corners[column, row] = LetItSnow(Point, column, row);
        }

        for (int column = 0; column < columns; column++)
        {
            for (int row = 0; row < rows; row++)
            {
                var a = corners[column, row];
                var b = corners[column + 1, row];
                var c = corners[column + 1, row + 1];
                var d = corners[column, row + 1];
                float shade = stage.Between(-1, 1);
                AddTriangle(stage.Solid, a, b, c, shade);
                AddTriangle(stage.Solid, a, c, d, shade);
            }
        }
    }

    /// <summary>
    /// Decides how much snow stays on a corner of the grid, by looking at its neighbors: how steep is it here, and is
    /// this a ridge, higher than what lies left and right of it, or a gully, which is lower?
    /// </summary>
    static Corner LetItSnow(Func<int, int, Vector3> point, int column, int row)
    {
        var here = point(column, row);
        var left = point(column - 1, row);
        var right = point(column + 1, row);
        var below = point(column, Math.Max(row - 1, 0));
        var above = point(column, row + 1);
        var normal = Vector3.Normalize(Vector3.Cross(right - left, above - below));

        float width = right.X - left.X;
        float ridge = (here.Y - (point(column - 2, row).Y + point(column + 2, row).Y) / 2) / width;
        // The wind and small avalanches draw this noise out along the way down, so it is narrow and high.
        float runnels = Noise(here.X * 0.21f, here.Y * 0.05f) + 0.5f * Noise(here.X * 0.47f, here.Y * 0.12f) - 0.75f;
        float cover = normal.Y - 0.60f - 0.55f * ridge + 0.34f * runnels;
        return new Corner(here, normal, cover);
    }

    /// <summary>
    /// The snow line does not care where our triangles are. So wherever it crosses one, cut that triangle in two along
    /// the line, and paint each side in its own color. The place on an edge where the cover is exactly 0 follows from
    /// the values at both ends. (On squares, this trick is known as marching squares.)
    /// </summary>
    static void AddTriangle(MeshBuilder mesh, Corner a, Corner b, Corner c, float shade)
    {
        // Turn it until the corner that is alone on its side of the line comes first.
        if (a.Cover > 0 == c.Cover > 0) (a, b, c) = (b, c, a);
        else if (a.Cover > 0 == b.Cover > 0) (a, b, c) = (c, a, b);
        if (a.Cover > 0 == b.Cover > 0)
        {
            AddPiece(mesh, a, b, c, a.Cover > 0, shade);
            return;
        }
        var towardB = OnSnowLine(a, b);
        var towardC = OnSnowLine(a, c);
        AddPiece(mesh, a, towardB, towardC, a.Cover > 0, shade);
        AddPiece(mesh, towardB, b, c, b.Cover > 0, shade);
        AddPiece(mesh, towardB, c, towardC, b.Cover > 0, shade);
    }

    static Corner OnSnowLine(Corner from, Corner to)
    {
        float share = from.Cover / (from.Cover - to.Cover);
        return new Corner(Vector3.Lerp(from.Position, to.Position, share),
            Vector3.Normalize(Vector3.Lerp(from.Normal, to.Normal, share)), 0);
    }

    /// <summary>Snow is soft, so it gets smooth normals. Rock is not: without a normal it shows its facets.</summary>
    static void AddPiece(MeshBuilder mesh, Corner a, Corner b, Corner c, bool isSnow, float shade)
    {
        var color = isSnow ? Snow * (1 + 0.02f * shade) : Rock * (1 + 0.10f * shade);
        foreach (var corner in new[] { a, b, c })
            mesh.Raw(corner.Position, isSnow ? corner.Normal : Vector3.Zero, color, default);
    }

    /// <summary>
    /// Ordinary noise makes round hills. Fold it in the middle, as if the valleys were turned up, and every fold is a
    /// sharp ridge. Then the same again, twice as fine and half as strong, and so on.
    /// </summary>
    static float Crags(float x, float y)
    {
        float sum = 0;
        float strength = 0.55f;
        for (int layer = 0; layer < Layers; layer++)
        {
            sum += strength * (1 - MathF.Abs(2 * Noise(x, y) - 1));
            x = x * 2.1f + 5.3f;
            y = y * 2.1f + 9.1f;
            strength *= 0.5f;
        }
        return sum;
    }
}
