using System.Numerics;

namespace Birds3D.Flocking;

/// <summary>
/// A path through the air, as many short straight pieces, that can be asked for "the point after 12 meters".
/// </summary>
public sealed class Route
{
    readonly Vector3[] _points;
    readonly float[] _distances;            // from the start to each point, along the path

    public Route(IReadOnlyList<Vector3> points)
    {
        _points = [.. points];
        _distances = new float[_points.Length];
        for (int i = 1; i < _points.Length; i++)
            _distances[i] = _distances[i - 1] + Vector3.Distance(_points[i], _points[i - 1]);
    }

    /// <summary>In meters.</summary>
    public float Length => _distances[^1];
    public Vector3 End => _points[^1];

    /// <summary>Distances before the start or past the end give the first or last point.</summary>
    public Vector3 PointAt(float distance)
    {
        if (distance <= 0) return _points[0];
        if (distance >= Length) return End;

        // BinarySearch returns the bitwise complement of the next larger element if there is no exact match.
        int next = Array.BinarySearch(_distances, distance);
        if (next < 0) next = ~next;
        float pieceLength = MathF.Max(_distances[next] - _distances[next - 1], 1e-4f);
        return Vector3.Lerp(_points[next - 1], _points[next], (distance - _distances[next - 1]) / pieceLength);
    }
}
