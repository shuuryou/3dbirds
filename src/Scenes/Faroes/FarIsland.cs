using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Faroes;

/// <summary>
/// The islands on the horizon. They are what is left of a stack of lava flows, one on top of the other, so every slope
/// is a staircase: a dark wall, a green step, a dark wall. And they are tilted, with a gentle side and a sheer one.
/// </summary>
static class FarIsland
{
    const int Steps = 7;

    static readonly Vector3 Rock = Hex(0x4A5058);
    static readonly Vector3 Grass = Hex(0x68804A);

    /// <param name="foot">The left end of the shore, at sea level.</param>
    /// <param name="size">Length, height and depth in meters.</param>
    /// <param name="summit">Where the highest point is: 0 at the left end, 1 at the right.</param>
    public static void Add(Stage stage, Vector3 foot, Vector3 size, float summit)
    {
        float seed = foot.X * 0.1f;

        // Rises evenly toward the summit, and ends in a cliff on the other side.
        float Skyline(float u)
        {
            float rise = u < summit ? MathF.Pow(u / summit, 1.3f) : MathF.Pow((1 - u) / (1 - summit), 0.45f);
            return rise * (0.90f + 0.20f * Noise(u * 9 + seed, 1));
        }

        Vector3 Point(float u, float v)
        {
            float up = 1 - v;                                               // v runs down, see Surface
            float gully = 0.05f * Noise(u * 26 + seed, up * 2);
            return foot + new Vector3(u * size.X, Skyline(u) * up * size.Y, -(StairDepth(up) + gully) * size.Z);
        }

        stage.Solid.AddSurface(columns: 90, rows: Steps * 4, Point, (u, v, normal) =>
        {
            float flat = SmoothStep(0.25f, 0.65f, normal.Y);
            float patches = Noise(u * 40 + seed, v * 16);
            float green = MathF.Max(flat, 0.55f * SmoothStep(0.55f, 0.8f, patches));
            return Mix(Rock * (0.8f + 0.4f * patches), Grass, green);
        });
    }

    /// <summary>How far back the slope is at this height, both 0..1: nothing on a wall, a lot on a step.</summary>
    static float StairDepth(float up)
    {
        float step = up * Steps;
        float whole = MathF.Floor(step);
        return (whole + SmoothStep(0.62f, 1, step - whole)) / Steps;
    }
}
