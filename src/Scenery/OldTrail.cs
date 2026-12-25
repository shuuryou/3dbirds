using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>
/// A wandering line of footprints: something crossed here in the night. They are of the same kind as the ones that are
/// made while we watch (see <see cref="Footprints"/>), but fainter, and they stay.
/// </summary>
public static class OldTrail
{
    const float Strength = 0.75f;           // it has snowed on them, or the wind has been at them

    /// <param name="from">Start as (x, z).</param>
    /// <param name="to">End as (x, z).</param>
    /// <param name="bend">How far the trail swings out sideways, in meters.</param>
    /// <param name="size">The length of one print in meters.</param>
    /// <param name="stride">Meters from one print to the next.</param>
    public static void Add(Stage stage, Vector2 from, Vector2 to, float bend, PrintShape shape, float size,
        float stride)
    {
        float length = Vector2.Distance(from, to);
        var direction = (to - from) / length;
        var sideways = new Vector2(-direction.Y, direction.X);

        Vector2 PointAt(float walked) =>
            from + direction * walked + sideways * (MathF.Sin(walked / length * MathF.PI * 1.6f) * bend);

        for (int step = 0; step * stride < length; step++)
        {
            var here = PointAt(step * stride);
            var ahead = PointAt(step * stride + 0.1f) - here;
            int foot = step % 2 * 2 - 1;            // -1 left, 1 right
            var place = here + sideways * (foot * size * 0.35f);
            stage.Footprints?.PressOld(shape, stage.OnGround(place.X, place.Y), MathF.Atan2(ahead.X, ahead.Y), size,
                Strength);
        }
    }

    /// <summary>A groove along a row of points (x, z): a wheel, a runner, a ski.</summary>
    /// <param name="width">In meters.</param>
    public static void AddLine(Stage stage, IReadOnlyList<Vector2> points, PrintShape shape, float width)
    {
        for (int i = 0; i + 1 < points.Count; i++)
        {
            var start = points[i];
            var way = points[i + 1] - start;
            stage.Footprints?.PressOld(shape, stage.OnGround(start.X, start.Y), MathF.Atan2(way.X, way.Y), width,
                Strength, way.Length());
        }
    }
}
