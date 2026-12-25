using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A thick layer of old snow on a roof or a pile of logs, with the round edges that make it look soft. It lies on any
/// surface that can be written as a formula, see <see cref="Surface"/>.
/// </summary>
/// <param name="under">What it lies on. Seen from above, u runs to the right and v toward the front.</param>
/// <param name="thickness">In the middle, in meters.</param>
public sealed class SnowBlanket(Func<float, float, Vector3> under, float thickness)
{
    static readonly Vector3 Lit = Hex(0xEEF3FC);
    static readonly Vector3 Edge = Hex(0xC3D2EC);

    /// <summary>A point on top of the snow, also for whoever wants to sit there.</summary>
    public Vector3 Top(float u, float v)
    {
        var spot = under(u, v);
        float drift = 0.80f + 0.40f * Noise(spot.X * 0.9f + 20, spot.Z * 0.9f + spot.Y);
        // The square root makes the edge steep at the bottom and flat on top, like the rim of a cushion.
        float height = thickness * drift * MathF.Sqrt(Inside(u) * Inside(v));
        return spot + new Vector3(0, height, 0);
    }

    /// <summary>1 almost everywhere, and 0 at both ends. A high power keeps the fall for the last moment.</summary>
    static float Inside(float place) => MathF.Max(1 - MathF.Pow(MathF.Abs(place * 2 - 1), 7), 0);

    public void AddTo(MeshBuilder mesh, int columns = 20, int rows = 16) =>
        mesh.AddSurface(columns, rows, (u, v) => Top(Crowd(u), Crowd(v)),
            (_, _, normal) => Mix(Edge, Lit, normal.Y * 1.5f - 0.3f));

    /// <summary>Moves the lines of the grid toward the edges: that is where the curve is, so spend the corners there.
    /// </summary>
    static float Crowd(float place) => Math.Clamp(0.4f * place + 0.6f * SmoothStep(0, 1, place), 0, 1);
}
