using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>The dark scars across the white bark of a birch, for a trunk that is made of tubes.</summary>
public static class BirchBark
{
    const float Reach = 0.62f;              // of a side of the tube, to the left and to the right of an edge
    const float JustAbove = 1.012f;         // the bark, so that the two surfaces do not fight for the same pixels

    static readonly Vector3 Scar = Hex(0x35302E);

    /// <summary>
    /// A tube that looks round has flat sides. A scar that followed the true circle would stand off in the middle of
    /// each side, and show against the sky as a splinter. So it lies on the two flat sides next to an edge.
    /// </summary>
    /// <param name="sides">As many as the tube has.</param>
    /// <param name="along">Where on the tube: 0 at its start, 1 at its end.</param>
    /// <param name="angle">Which way it looks, in radians, seen from above. It moves to the nearest edge.</param>
    /// <param name="height">In meters.</param>
    public static void AddScar(MeshBuilder mesh, Vector3 start, Vector3 end, float startRadius, float endRadius,
        int sides, float along, float angle, float height)
    {
        var axis = Vector3.Normalize(end - start);
        var (across, around) = MeshBuilder.CircleAround(axis);
        Vector3 Edge(int number)
        {
            var (sine, cosine) = MathF.SinCos(number * MathF.Tau / sides);
            return across * cosine + around * sine;
        }

        var wanted = Mathematics.OnCircle(angle, 1);
        int nearest = Enumerable.Range(0, sides).MaxBy(number => Vector3.Dot(Edge(number), wanted));
        float radius = float.Lerp(startRadius, endRadius, along) * JustAbove;
        var center = Vector3.Lerp(start, end, along);
        var middle = center + Edge(nearest) * radius;
        var up = axis * height;
        foreach (int side in new[] { -1, 1 })
        {
            var tip = Vector3.Lerp(middle, center + Edge(nearest + side) * radius, Reach);
            mesh.Quad(tip, middle, middle + up, tip + up * 0.5f, Scar);
        }
    }
}
