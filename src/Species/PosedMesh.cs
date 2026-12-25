using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Species;

/// <summary>Part IDs must match world.vert.</summary>
public enum BirdPart { Body = 0, Wing = 1, LeftLeg = 2, RightLeg = 3 }

/// <summary>
/// Corresponding vertices in both poses. Follow weights head or foot motion from zero at the torso to one at the
/// extremity.
/// </summary>
public readonly record struct PosedPoint(Vector3 Perched, Vector3 Flying, float Follow = 0)
{
    public static PosedPoint operator +(PosedPoint point, PosedPoint offset) =>
        point with { Perched = point.Perched + offset.Perched, Flying = point.Flying + offset.Flying };

    public static PosedPoint operator *(PosedPoint point, float factor) =>
        point with { Perched = point.Perched * factor, Flying = point.Flying * factor };

    public static PosedPoint Mix(PosedPoint a, PosedPoint b, float amount) => new(
        Vector3.Lerp(a.Perched, b.Perched, amount),
        Vector3.Lerp(a.Flying, b.Flying, amount),
        float.Lerp(a.Follow, b.Follow, amount));
}

/// <summary>
/// Stores perched and flying positions in the position and normal buffers. The vertex shader interpolates
/// between poses. Sheet tessellates each body surface into a grid.
/// </summary>
public sealed class PosedMesh(BirdDetail detail)
{
    const float TooSmallToFace = 1e-12f;

    readonly record struct Vertex(PosedPoint Point, PosedPoint Normal, Vector3 Color);

    public MeshBuilder Vertices { get; } = new();

    /// <summary>How many cells the parts of the bird should use.</summary>
    public BirdDetail Detail { get; } = detail;

    /// <summary>
    /// Adds a grid of cells. <paramref name="point"/> says where each crossing (row, column) of the grid lies and
    /// <paramref name="color"/> which color it has; the graphics card blends the colors in between.
    /// </summary>
    /// <param name="isTube">The last column joins the first again, as around a body.</param>
    /// <param name="part">What the vertex shader should do with it: turn it, beat it or let it walk.</param>
    public void Sheet(int rows, int columns, Func<int, int, PosedPoint> point, Func<int, int, Vector3> color,
        bool isTube = false, BirdPart part = BirdPart.Body)
    {
        var points = new PosedPoint[rows + 1, columns + 1];
        for (int row = 0; row <= rows; row++)
        {
            for (int column = 0; column <= columns; column++)
                points[row, column] = point(row, column);
        }

        var grid = new Vertex[rows + 1, columns + 1];
        for (int row = 0; row <= rows; row++)
        {
            for (int column = 0; column <= columns; column++)
            {
                var normal = NormalAt(points, row, column, isTube);
                grid[row, column] = new Vertex(points[row, column], normal, color(row, column));
            }
        }

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                AddTriangle(grid[row, column], grid[row + 1, column], grid[row + 1, column + 1], part);
                AddTriangle(grid[row, column], grid[row + 1, column + 1], grid[row, column + 1], part);
            }
        }
    }

    /// <summary>A small ball, such as an eye.</summary>
    public void Ball(PosedPoint center, Vector3 radii, Vector3 color)
    {
        const int rows = 4;
        const int columns = 10;
        Sheet(rows, columns,
            (row, column) =>
            {
                float down = row * MathF.PI / rows;
                float around = column * MathF.Tau / columns;
                var direction = Mathematics.OnCircle(around, MathF.Sin(down), MathF.Cos(down));
                return center + new PosedPoint(direction * radii, direction * radii);
            },
            (_, _) => color,
            isTube: true);
    }

    /// <summary>
    /// The normal is the direction a surface faces, and decides how much light it catches. With one normal per
    /// triangle you see every facet; sharing them between neighboring triangles makes the surface look round. Here
    /// it follows from the neighbors in the grid: their cross product stands upright on the surface.
    /// </summary>
    static PosedPoint NormalAt(PosedPoint[,] points, int row, int column, bool isTube)
    {
        int lastRow = points.GetLength(0) - 1;
        int lastColumn = points.GetLength(1) - 1;
        var above = points[Math.Max(row - 1, 0), column];
        var below = points[Math.Min(row + 1, lastRow), column];
        int left = column > 0 ? column - 1 : isTube ? lastColumn - 1 : 0;
        int right = column < lastColumn ? column + 1 : isTube ? 1 : lastColumn;
        var before = points[row, left];
        var after = points[row, right];
        return new PosedPoint(
            Upright(below.Perched - above.Perched, after.Perched - before.Perched),
            Upright(below.Flying - above.Flying, after.Flying - before.Flying));
    }

    /// <summary>Zero where the surface shrinks to a point; the shader then looks at the triangle itself.</summary>
    static Vector3 Upright(Vector3 alongRows, Vector3 alongColumns)
    {
        var upright = Vector3.Cross(alongRows, alongColumns);
        return upright.LengthSquared() < TooSmallToFace ? Vector3.Zero : Vector3.Normalize(upright);
    }

    void AddTriangle(Vertex a, Vertex b, Vertex c, BirdPart part)
    {
        if (IsFlat(a.Point.Perched, b.Point.Perched, c.Point.Perched)
            && IsFlat(a.Point.Flying, b.Point.Flying, c.Point.Flying)) return;
        AddVertex(a, part);
        AddVertex(b, part);
        AddVertex(c, part);
    }

    /// <summary>At the end of a tube the cells shrink to triangles, and half of them to nothing.</summary>
    static bool IsFlat(Vector3 a, Vector3 b, Vector3 c) =>
        Vector3.Cross(b - a, c - a).LengthSquared() < TooSmallToFace;

    /// <summary>
    /// With two positions there is no room for the two normals in the usual slots, so they travel in slots that are
    /// meant for textures: the perched normal in the tangent, the flying one in what is left. See world.vert.
    /// </summary>
    void AddVertex(Vertex vertex, BirdPart part)
    {
        var (perched, flying, follow) = vertex.Point;
        var normal = vertex.Normal;
        Vertices.Raw(position: perched, normal: flying, vertex.Color, extra: new Vector2((float)part, follow));
        Vertices.Tangents.Add(new Vector4(normal.Perched, normal.Flying.Z));
        Vertices.MoreExtras.Add(new Vector2(normal.Flying.X, normal.Flying.Y));
    }
}
