using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos;

/// <summary>A woolen thread between two animals, drawn as a row of short rods along a curve.</summary>
public sealed class Yarn
{
    const int Pieces = 30;
    const float Thickness = 0.015f;         // meters; far too thick, but a real thread would be a tenth of a pixel

    readonly Vector3[] _points = new Vector3[Pieces + 1];

    /// <param name="corners">What it passes, from the jumper to the one who pulls.</param>
    /// <param name="slack">How far it hangs down in the middle, in meters; 0 is taut.</param>
    /// <param name="ground">Height of the land: a slack thread lies on the grass.</param>
    public void Lay(IReadOnlyList<Vector3> corners, float slack, Func<float, float, float> ground)
    {
        for (int i = 0; i <= Pieces; i++)
        {
            float along = i / (float)Pieces;
            var point = Mathematics.PointOnCurve(corners, along * (corners.Count - 1));
            // A parabola: nothing at both ends, and all of the slack halfway.
            point.Y -= slack * 4 * along * (1 - along);
            // Slack thread does not lie straight either.
            point.Z += 0.16f * slack * MathF.Sin(along * 17) * along * (1 - along) * 4;
            bool isBetween = i is > 0 and < Pieces;
            if (isBetween) point.Y = MathF.Max(point.Y, ground(point.X, point.Z) + 0.03f);
            _points[i] = point;
        }
    }

    /// <param name="color">Asked with the distance from the jumper along the thread, in meters.</param>
    public void Draw(Renderer renderer, Func<float, Vector3> color)
    {
        float distance = 0;
        for (int i = 0; i < Pieces; i++)
        {
            float length = Vector3.Distance(_points[i], _points[i + 1]);
            renderer.DrawRod(_points[i], _points[i + 1], Thickness, color(distance + length / 2));
            distance += length;
        }
    }
}
