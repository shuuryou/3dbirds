using System.Numerics;

namespace Birds3D.Engine;

/// <summary>Tessellates a parametric surface over the unit square.</summary>
public static class Surface
{
    /// <param name="columns">Steps along u.</param>
    /// <param name="rows">Steps along v.</param>
    /// <param name="point">
    /// The formula. Seen from the outside, u runs to the right and v toward the bottom of the sheet; the other way
    /// around, the light falls on the wrong side.
    /// </param>
    /// <param name="color">Asked at every corner with u, v and the direction that the surface faces there.</param>
    /// <param name="inParallel">
    /// Works out several columns at the same time, for something large that is built again in every frame. Only for
    /// formulas that change nothing and take no random numbers.
    /// </param>
    public static void AddSurface(this MeshBuilder mesh, int columns, int rows, Func<float, float, Vector3> point,
        Func<float, float, Vector3, Vector3> color, bool inParallel = false)
    {
        var extra = new Vector2(mesh.Sway, mesh.Glow);
        var corners = new (Vector3 Position, Vector3 Normal, Vector3 Color)[columns + 1, rows + 1];

        void PlaceColumn(int column)
        {
            for (int row = 0; row <= rows; row++)
            {
                float u = column / (float)columns;
                float v = row / (float)rows;
                var normal = NormalAt(point, u, v, 0.35f / columns, 0.35f / rows);
                corners[column, row] = (mesh.ToWorld(point(u, v)), mesh.ToWorldNormal(normal), color(u, v, normal));
            }
        }

        if (inParallel) Parallel.For(0, columns + 1, PlaceColumn);
        else
        {
            for (int column = 0; column <= columns; column++)
                PlaceColumn(column);
        }

        void AddCorner(int column, int row)
        {
            var corner = corners[column, row];
            mesh.Raw(corner.Position, corner.Normal, corner.Color, extra);
        }

        for (int column = 0; column < columns; column++)
        {
            for (int row = 0; row < rows; row++)
            {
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
    /// Take a small step to either side and up and down. Those two directions lie in the surface, and their cross
    /// product stands upright on it.
    /// </summary>
    static Vector3 NormalAt(Func<float, float, Vector3> point, float u, float v, float stepU, float stepV)
    {
        var across = point(u + stepU, v) - point(u - stepU, v);
        var down = point(u, v + stepV) - point(u, v - stepV);
        var normal = Vector3.Cross(down, across);
        return normal.LengthSquared() < 1e-12f ? Vector3.UnitY : Vector3.Normalize(normal);
    }
}
