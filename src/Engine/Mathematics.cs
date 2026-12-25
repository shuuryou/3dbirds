using System.Numerics;

namespace Birds3D.Engine;

/// <summary>The handful of formulas that keep turning up when shapes and movement are described in code.</summary>
public static class Mathematics
{
    /// <summary>
    /// A point on a flat circle around the origin, at height <paramref name="y"/>. Angle in radians:
    /// 0 is +X (right), a quarter turn (Tau / 4) is +Z (toward the viewer).
    /// </summary>
    public static Vector3 OnCircle(float angle, float radius, float y = 0) =>
        new(MathF.Cos(angle) * radius, y, MathF.Sin(angle) * radius);

    /// <summary>
    /// 0 up to <paramref name="from"/>, 1 beyond <paramref name="to"/>, and a gentle S-curve in between.
    /// With from larger than to it runs the other way, which is handy for "strong nearby, fading with distance".
    /// </summary>
    public static float SmoothStep(float from, float to, float value)
    {
        float t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>
    /// Smooth random hills between 0 and 1: every whole-numbered grid point has a fixed random height, and
    /// everything in between is blended. Unlike a random number, neighbors are similar and the same place always
    /// gives the same answer. Scale the arguments down for wide hills, up for small bumps.
    /// </summary>
    public static float Noise(float x, float y)
    {
        int column = (int)MathF.Floor(x);
        int row = (int)MathF.Floor(y);
        float acrossCell = x - column;
        float downCell = y - row;
        acrossCell = acrossCell * acrossCell * (3 - 2 * acrossCell);
        downCell = downCell * downCell * (3 - 2 * downCell);

        float near = float.Lerp(GridHeight(column, row), GridHeight(column + 1, row), acrossCell);
        float far = float.Lerp(GridHeight(column, row + 1), GridHeight(column + 1, row + 1), acrossCell);
        return float.Lerp(near, far, downCell);
    }

    static float GridHeight(int column, int row)
    {
        uint hash = (uint)(column * 374761393 + row * 668265263);
        hash = (hash ^ (hash >> 13)) * 1274126177;
        return ((hash ^ (hash >> 16)) & 0xffff) / 65535f;
    }

    /// <summary>
    /// Treats a list of values as a line through evenly spaced points, and reads it anywhere from 0 (the first value)
    /// to 1 (the last).
    /// </summary>
    public static float Sample(float[] values, float t)
    {
        float position = Math.Clamp(t, 0, 1) * (values.Length - 1);
        int index = Math.Min((int)position, values.Length - 2);
        return values[index] + (values[index + 1] - values[index]) * (position - index);
    }

    /// <summary>
    /// A smooth curve through a row of points: this is the stretch from <paramref name="b"/> (t = 0) to
    /// <paramref name="c"/> (t = 1). The points before and after it decide in which direction it passes them.
    /// </summary>
    public static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
        0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

    /// <summary>
    /// Reads a row of points as one smooth line: 0 is the first point, 1 the second, and 1.5 halfway to the third.
    /// </summary>
    public static Vector3 PointOnCurve(IReadOnlyList<Vector3> points, float position) =>
        PointOnCurve(points, point => point, position);

    /// <summary>The same for a row of things that each have a point, or any other three numbers.</summary>
    public static Vector3 PointOnCurve<T>(IReadOnlyList<T> things, Func<T, Vector3> point, float position)
    {
        int last = things.Count - 1;
        position = Math.Clamp(position, 0, last);
        int index = Math.Min((int)position, last - 1);
        return CatmullRom(
            point(things[Math.Max(index - 1, 0)]),
            point(things[index]),
            point(things[index + 1]),
            point(things[Math.Min(index + 2, last)]),
            position - index);
    }

    /// <summary>
    /// Finds a knee. Hip and foot are given and both bones have a fixed length, so the knee can only be in one place,
    /// given the direction in which it bends. Working back from the foot like this is called inverse kinematics; for
    /// two bones it is the law of cosines. Elbows work the same way, they only bend toward the other side.
    /// </summary>
    public static Vector3 FindJoint(Vector3 hip, Vector3 foot, float thigh, float shin, Vector3 bendToward)
    {
        var toFoot = foot - hip;
        float distance = Math.Clamp(toFoot.Length(), 0.1f, thigh + shin - 0.002f);
        var direction = Vector3.Normalize(toFoot);

        float along = (thigh * thigh - shin * shin + distance * distance) / (2 * distance);
        float outward = MathF.Sqrt(MathF.Max(thigh * thigh - along * along, 0));
        var bend = Vector3.Normalize(bendToward - direction * Vector3.Dot(bendToward, direction));
        return hip + direction * along + bend * outward;
    }

    /// <summary>
    /// Moves a value toward a goal, fast at first and slower as it gets close. A higher rate is quicker.
    /// The exponent makes it behave the same at 30 and at 144 frames per second.
    /// </summary>
    public static float EaseToward(float value, float goal, float rate, float dt) =>
        value + (goal - value) * (1 - MathF.Exp(-rate * dt));
}
