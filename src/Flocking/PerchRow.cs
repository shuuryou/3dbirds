using System.Numerics;

namespace Birds3D.Flocking;

/// <summary>
/// A branch, a rail or the ridge of a roof: not a handful of separate places, but one line on which a bird can shuffle
/// sideways. Places on it are given in meters from its beginning.
/// </summary>
public sealed class PerchRow
{
    readonly Vector3[] _line;
    readonly float[] _meters;               // how far along the row each point of the line is

    /// <summary>The way that birds on it look, across the row.</summary>
    public Vector3 Facing { get; }
    public float Length => _meters[^1];

    /// <param name="line">Two points for a rail, more for a crooked branch: the top of it, where the feet go.</param>
    public PerchRow(IEnumerable<Vector3> line, Vector3 facing)
    {
        _line = [.. line];
        _meters = new float[_line.Length];
        for (int i = 1; i < _line.Length; i++)
            _meters[i] = _meters[i - 1] + Vector3.Distance(_line[i - 1], _line[i]);
        Facing = facing;
    }

    public Vector3 PointAt(float meters)
    {
        int i = 1;
        while (i < _line.Length - 1 && _meters[i] < meters)
            i++;
        float share = (meters - _meters[i - 1]) / (_meters[i] - _meters[i - 1]);
        return Vector3.Lerp(_line[i - 1], _line[i], Math.Clamp(share, 0, 1));
    }

    /// <summary>The other way around: how far along the row the nearest point of it is.</summary>
    public float PlaceOf(Vector3 point)
    {
        float best = 0;
        float nearest = float.MaxValue;
        for (int i = 1; i < _line.Length; i++)
        {
            var piece = _line[i] - _line[i - 1];
            float share = Math.Clamp(Vector3.Dot(point - _line[i - 1], piece) / piece.LengthSquared(), 0, 1);
            float distance = Vector3.DistanceSquared(point, _line[i - 1] + piece * share);
            if (distance >= nearest) continue;
            nearest = distance;
            best = _meters[i - 1] + piece.Length() * share;
        }
        return best;
    }

    /// <summary>Adds a perch at every <paramref name="gap"/> meters of the row.</summary>
    /// <param name="sheds">See <see cref="Perch.Sheds"/>.</param>
    public void AddPerches(List<Perch> perches, float gap, bool sheds = false)
    {
        int count = Math.Max(1, (int)(Length / gap));
        for (int i = 0; i < count; i++)
        {
            var spot = PointAt((i + 0.5f) * Length / count);
            perches.Add(new Perch(spot, Vector3.UnitY, Facing) { Row = this, Sheds = sheds });
        }
    }
}
