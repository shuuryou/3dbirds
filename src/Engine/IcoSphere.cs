using System.Collections.Concurrent;
using System.Numerics;

namespace Birds3D.Engine;

public readonly record struct Triangle(Vector3 A, Vector3 B, Vector3 C);

/// <summary>A ball as a list of corners, and for each triangle the numbers of three of them.</summary>
public sealed record IndexedBall(Vector3[] Corners, int[] Order);

/// <summary>
/// A ball of radius 1 made of nearly equal triangles. It starts as an icosahedron (a twenty-sided die); each level
/// of detail splits every triangle into four and pushes the new corners out to the surface of the ball.
/// </summary>
public static class IcoSphere
{
    // Scenes are built on a background thread while the current one draws, so this cache must be thread-safe.
    static readonly ConcurrentDictionary<int, IReadOnlyList<Triangle>> Cache = [];

    /// <summary>Detail 0 has 20 triangles, 1 has 80, 2 has 320, 3 has 1280.</summary>
    public static IReadOnlyList<Triangle> Triangles(int detail) => Cache.GetOrAdd(detail, Create);

    static readonly ConcurrentDictionary<int, IndexedBall> IndexedCache = [];

    /// <summary>The same ball, but every corner is only there once.</summary>
    public static IndexedBall Indexed(int detail) => IndexedCache.GetOrAdd(detail, CreateIndexed);

    static IndexedBall CreateIndexed(int detail)
    {
        var numbers = new Dictionary<Vector3, int>();
        var order = new List<int>();
        foreach (var (a, b, c) in Triangles(detail))
        {
            foreach (var corner in new[] { a, b, c })
            {
                if (!numbers.TryGetValue(corner, out int number))
                {
                    number = numbers.Count;
                    numbers[corner] = number;
                }
                order.Add(number);
            }
        }
        return new IndexedBall([.. numbers.OrderBy(pair => pair.Value).Select(pair => pair.Key)], [.. order]);
    }

    static IReadOnlyList<Triangle> Create(int detail)
    {
        var triangles = Icosahedron();
        for (int level = 0; level < detail; level++)
            triangles = Subdivide(triangles);
        return triangles;
    }

    static List<Triangle> Icosahedron()
    {
        // The twelve corners are those of three golden rectangles, each at right angles to the other two.
        float golden = (1f + MathF.Sqrt(5f)) / 2f;
        Vector3[] corners =
        [
            new(-1, golden, 0), new(1, golden, 0), new(-1, -golden, 0), new(1, -golden, 0),
            new(0, -1, golden), new(0, 1, golden), new(0, -1, -golden), new(0, 1, -golden),
            new(golden, 0, -1), new(golden, 0, 1), new(-golden, 0, -1), new(-golden, 0, 1),
        ];
        // Three corner numbers per triangle.
        int[] faces =
        [
            0, 11, 5,   0, 5, 1,   0, 1, 7,    0, 7, 10,  0, 10, 11,
            1, 5, 9,    5, 11, 4,  11, 10, 2,  10, 7, 6,  7, 1, 8,
            3, 9, 4,    3, 4, 2,   3, 2, 6,    3, 6, 8,   3, 8, 9,
            4, 9, 5,    2, 4, 11,  6, 2, 10,   8, 6, 7,   9, 8, 1,
        ];
        var triangles = new List<Triangle>();
        for (int i = 0; i < faces.Length; i += 3)
        {
            var a = Vector3.Normalize(corners[faces[i]]);
            var b = Vector3.Normalize(corners[faces[i + 1]]);
            var c = Vector3.Normalize(corners[faces[i + 2]]);
            triangles.Add(new Triangle(a, b, c));
        }
        return triangles;
    }

    static List<Triangle> Subdivide(List<Triangle> triangles)
    {
        var result = new List<Triangle>(triangles.Count * 4);
        foreach (var (a, b, c) in triangles)
        {
            var ab = Vector3.Normalize(a + b);
            var bc = Vector3.Normalize(b + c);
            var ca = Vector3.Normalize(c + a);
            result.Add(new Triangle(a, ab, ca));
            result.Add(new Triangle(b, bc, ab));
            result.Add(new Triangle(c, ca, bc));
            result.Add(new Triangle(ab, bc, ca));
        }
        return result;
    }
}
