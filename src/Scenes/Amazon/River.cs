using System.Numerics;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Scenes.Amazon;

/// <summary>
/// The course of the river: a wide, slow bend in front of us that comes out of the forest between two banks. Each bank
/// is a line on the map, and everything else follows from the distance to that line.
/// </summary>
static class River
{
    public const float Level = -0.9f;       // meters; the ground on our side is at about 0

    // Corners on the map as (x, z). Walking along them, the land is on the left-hand side.
    static readonly Vector2[] LeftCorners =
    [
        new(-60, 3), new(-34, 1.5f), new(-25, -0.8f), new(-19, -2.6f), new(-13.5f, -3.2f), new(-9, -3.6f),
        new(-6.2f, -5.4f), new(-5.6f, -9), new(-7, -15), new(-9.5f, -26), new(-14, -42), new(-24, -62), new(-60, -84),
    ];
    static readonly Vector2[] RightCorners =
    [
        new(-60, -104), new(-20, -82), new(-6, -60), new(0.5f, -40), new(3.8f, -24), new(5.4f, -10),
        new(7.4f, -1.5f), new(13, 1.8f), new(22, 2.6f), new(34, 3), new(60, 4),
    ];

    static readonly Vector2[] LeftBank = Smooth(LeftCorners);
    static readonly Vector2[] RightBank = Smooth(RightCorners);

    /// <summary>How far a place is behind the bank with the clay, in meters; below zero is on the river side.</summary>
    public static float BehindLeftBank(float x, float z) => DistanceBehind(LeftBank, new(x, z));

    public static float BehindRightBank(float x, float z) => DistanceBehind(RightBank, new(x, z));

    /// <summary>A point on the left bank: 0 is the first corner, 1 the second, and so on.</summary>
    public static Vector3 OnLeftBank(float corner) => PointOnCurve(LeftCorners, ToMap, corner);

    static Vector3 ToMap(Vector2 corner) => new(corner.X, 0, corner.Y);

    static Vector2[] Smooth(Vector2[] corners)
    {
        const int steps = 5;
        var line = new Vector2[(corners.Length - 1) * steps + 1];
        for (int i = 0; i < line.Length; i++)
        {
            var point = PointOnCurve(corners, ToMap, i / (float)steps);
            line[i] = new Vector2(point.X, point.Z);
        }
        return line;
    }

    /// <summary>
    /// The distance to the nearest piece of the line. The sign tells the side: the "cross product" of two flat vectors
    /// is a single number, positive if the second lies to the right of the first on our map, and negative to the left.
    /// </summary>
    static float DistanceBehind(Vector2[] line, Vector2 place)
    {
        float nearest = float.MaxValue;
        float side = 1;
        for (int i = 1; i < line.Length; i++)
        {
            var piece = line[i] - line[i - 1];
            var toPlace = place - line[i - 1];
            float along = Math.Clamp(Vector2.Dot(toPlace, piece) / piece.LengthSquared(), 0, 1);
            float squared = (toPlace - piece * along).LengthSquared();
            if (squared >= nearest) continue;
            nearest = squared;
            side = piece.X * toPlace.Y - piece.Y * toPlace.X;
        }
        return MathF.Sqrt(nearest) * (side < 0 ? 1 : -1);
    }
}
