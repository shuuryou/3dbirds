using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Species;

/// <summary>
/// Where the tips of the flight feathers go on a spread wing: at even steps along the edge of the outline, first
/// along the rear from body to tip, then around the tip. That gives a broad wing a fan of fingers and a narrow
/// one a point, without anybody having to place a feather. Points are (sideways from the shoulder, forward).
/// </summary>
sealed class WingOutline
{
    const int RearSteps = 16;

    readonly Shape _shape;
    readonly List<Vector2> _edge = [];

    public WingOutline(Shape shape)
    {
        _shape = shape;
        for (int i = 0; i <= RearSteps; i++)
        {
            float span = i / (float)RearSteps;
            _edge.Add(new Vector2(span * shape.WingLength, Rear(span)));
        }
        _edge.Add(new Vector2(shape.WingLength, float.Lerp(Rear(1), Front(1), 0.9f)));
    }

    public float Front(float span) => Mathematics.Sample(_shape.WingFront, span);
    public float Rear(float span) => Mathematics.Sample(_shape.WingRear, span);

    /// <summary>The front-to-rear position of a point: 0 on the front edge, 1 on the rear edge.</summary>
    public float Chord(float span, float forward) =>
        Math.Clamp((Front(span) - forward) / MathF.Max(Front(span) - Rear(span), 0.01f), 0, 1);

    /// <param name="feather">0 is the innermost feather, 1 the outermost.</param>
    public Vector2 Tip(float feather)
    {
        float total = 0;
        for (int i = 1; i < _edge.Count; i++)
            total += Vector2.Distance(_edge[i - 1], _edge[i]);

        float left = Math.Clamp(feather, 0, 1) * total;
        for (int i = 1; i < _edge.Count; i++)
        {
            float length = Vector2.Distance(_edge[i - 1], _edge[i]);
            if (left <= length) return Vector2.Lerp(_edge[i - 1], _edge[i], left / length);
            left -= length;
        }
        return _edge[^1];
    }

    /// <summary>
    /// The feathers grow from the arm. The inner ones stand straight behind it; the outer ones all spring from the
    /// hand, close together, and spread out like a fan.
    /// </summary>
    public Vector2 Root(float feather)
    {
        float tipSpan = MathF.Min(Tip(feather).X / _shape.WingLength, 1);
        float span = BirdWings.HandEnd * (1 - MathF.Pow(1 - tipSpan, 1.35f));
        float chord = float.Lerp(0.38f, 0.04f, feather * feather);
        return new Vector2(span * _shape.WingLength, float.Lerp(Front(span), Rear(span), chord));
    }
}
