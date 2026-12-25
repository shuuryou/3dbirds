using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>Turns the height function of a stage into a surface.</summary>
public static class Terrain
{
    /// <summary>
    /// Lays the ground as a grid of small tiles. <paramref name="color"/> is asked at every corner, with x, z and
    /// the direction in which the ground faces there.
    /// </summary>
    /// <param name="columns">Fewer will do where plants hide most of the ground.</param>
    /// <param name="skipBelow">
    /// Tiles that lie completely below this height are left out. Use it for a deep sea: its bed would be drawn with all
    /// its light and shadow, only to have water painted over it.
    /// </param>
    /// <param name="middle">
    /// The X of the middle column at a given Z; 0 everywhere if left out. For a stream that winds: with columns that
    /// wind along, its banks are smooth. Across straight columns they would be stairs.
    /// </param>
    public static void Add(Stage stage, Func<float, float, Vector3, Vector3> color, int columns = 150, int rows = 120,
        float skipBelow = float.NegativeInfinity, Func<float, float>? middle = null)
    {
        var positions = new Vector3[columns + 1, rows + 1];
        var normals = new Vector3[columns + 1, rows + 1];
        var colors = new Vector3[columns + 1, rows + 1];
        for (int column = 0; column <= columns; column++)
        {
            for (int row = 0; row <= rows; row++)
            {
                float z = RowDepth(row / (float)rows);
                float x = ColumnPosition(column * 2f / columns - 1, z) + (middle?.Invoke(z) ?? 0);
                var position = stage.OnGround(x, z);
                var normal = Slope(stage, position);
                positions[column, row] = position;
                normals[column, row] = normal;
                colors[column, row] = color(position.X, position.Z, normal);
            }
        }

        void AddCorner(int column, int row) =>
            stage.Solid.Raw(positions[column, row], normals[column, row], colors[column, row], default);

        for (int column = 0; column < columns; column++)
        {
            for (int row = 0; row < rows; row++)
            {
                float highest = MathF.Max(
                    MathF.Max(positions[column, row].Y, positions[column + 1, row].Y),
                    MathF.Max(positions[column, row + 1].Y, positions[column + 1, row + 1].Y));
                if (highest < skipBelow) continue;

                AddCorner(column, row);
                AddCorner(column + 1, row);
                AddCorner(column + 1, row + 1);

                AddCorner(column, row);
                AddCorner(column + 1, row + 1);
                AddCorner(column, row + 1);
            }
        }
    }

    /// <summary>
    /// Rows are close together at the front and far apart at the back: detail goes where the camera is.
    /// </summary>
    /// <param name="t">0 at the front, 1 at the back.</param>
    static float RowDepth(float t) => 36 - 60 * t - 150 * t * t * t;

    /// <summary>Columns are densest in the middle, and spread out with distance just as the view does.</summary>
    /// <param name="u">-1 at the left end, 1 at the right.</param>
    static float ColumnPosition(float u, float z)
    {
        float halfWidth = 75 + (34 - z) * 0.75f;
        return (u * 0.45f + u * u * u * 0.55f) * halfWidth;
    }

    /// <summary>
    /// The normal: the direction the ground faces, found by comparing the heights just left and right, and just
    /// behind and in front. Corners share it, so light flows smoothly over the hills and no tiles are visible.
    /// </summary>
    static Vector3 Slope(Stage stage, Vector3 at)
    {
        const float step = 0.35f;
        float acrossX = stage.Ground(at.X - step, at.Z) - stage.Ground(at.X + step, at.Z);
        float acrossZ = stage.Ground(at.X, at.Z - step) - stage.Ground(at.X, at.Z + step);
        return Vector3.Normalize(new Vector3(acrossX, 2 * step, acrossZ));
    }
}
