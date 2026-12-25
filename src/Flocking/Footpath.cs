using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Flocking;

/// <summary>
/// A path on the ground in soft curves, measured in meters. A curve through a few points does not say how long it is,
/// and whoever follows it by its own numbers runs faster where the points are further apart. So it is walked once in
/// small steps, and every step is written down with its distance from the start.
/// </summary>
public sealed class Footpath
{
    const int StepsPerPoint = 24;

    readonly Stage _stage;
    readonly Vector3[] _places;
    readonly float[] _meters;               // from the start to each of the places

    /// <param name="points">The path goes through all of them. Their height does not matter.</param>
    public Footpath(Stage stage, params Vector3[] points)
    {
        _stage = stage;
        int steps = (points.Length - 1) * StepsPerPoint;
        _places = new Vector3[steps + 1];
        _meters = new float[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            _places[i] = Mathematics.PointOnCurve(points, i / (float)StepsPerPoint) with { Y = 0 };
            if (i > 0) _meters[i] = _meters[i - 1] + Vector3.Distance(_places[i - 1], _places[i]);
        }
    }

    public float Length => _meters[^1];

    /// <summary>How many meters it is from the start to one of the points that were given, counted from 0.</summary>
    public float DistanceTo(int point) => _meters[point * StepsPerPoint];

    /// <summary>The place on the ground after so many meters.</summary>
    public Vector3 PlaceAt(float meters)
    {
        meters = Math.Clamp(meters, 0, Length);
        int next = Array.BinarySearch(_meters, meters);
        if (next < 0) next = ~next;         // not one of the places, but between two; this is the further one
        next = Math.Clamp(next, 1, _meters.Length - 1);
        float share = (meters - _meters[next - 1]) / (_meters[next] - _meters[next - 1]);
        var place = Vector3.Lerp(_places[next - 1], _places[next], share);
        return _stage.OnGround(place.X, place.Z);
    }
}
