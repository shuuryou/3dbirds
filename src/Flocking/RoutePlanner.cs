using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Flocking;

/// <summary>
/// Draws a new path from one side to the other for every crossing: a handful of points, joined by a smooth curve.
/// All lengths in meters.
/// </summary>
public sealed class RoutePlanner(Stage stage, Random rng)
{
    const int PiecesPerStretch = 16;
    const int PointsPerLoop = 5;
    const float LowestFlight = 2.5f;        // above the ground
    // Where the turn in front of the camera is. The birds cut that corner, so they stay a few meters further away: near
    // enough to see the feathers, far enough not to startle anybody.
    const float ClosestToCamera = 3.6f;
    const float SizeOfSmallVisitor = 0.5f;

    public Route Plan(Vector3 from, Vector3 to)
    {
        var plan = stage.Flight;
        var corners = new List<Vector3>
        {
            from + new Vector3(0, 1.5f, 0),
            Vector3.Lerp(from, to, 0.12f) + new Vector3(0, Between(2f, 3.5f), Between(1, 3)),
        };

        float height = Between(plan.MinHeight, plan.MaxHeight);
        int loops = plan.MaxLoops > 0 ? rng.Next(plan.MinLoops, plan.MaxLoops + 1) : 0;
        int turn = rng.Next(2) == 0 ? -1 : 1;           // clockwise or not
        for (int loop = 0; loop < loops; loop++)
            AddLoop(corners, plan, height, loop, turn);

        float depth = plan.Depth + Between(-plan.Sway, plan.Sway);
        if (plan.FlyPast > 0)
        {
            AddFlyPast(corners, plan.FlyPast * MathF.Sign(to.X - from.X), height, depth);
            corners.Add(Vector3.Lerp(from, to, 0.45f) with { Y = height * 0.45f });
        }
        else if (loops == 0)
        {
            corners.Add(Vector3.Lerp(from, to, 0.36f) with { Y = height * Between(0.8f, 1f), Z = depth });
            float drift = Between(-plan.Sway, plan.Sway) * 0.5f;
            corners.Add(Vector3.Lerp(from, to, 0.64f) with { Y = height, Z = depth + drift });
        }

        corners.Add(Vector3.Lerp(from, to, 0.88f) + new Vector3(0, Between(2.5f, 4), Between(1, 3)));
        corners.Add(to + new Vector3(0, 2f, 0));

        var path = Smooth(corners);
        StayAboveGround(path);
        return new Route(path);
    }

    /// <summary>
    /// How much more distance birds of this size keep from the camera than a pigeon does; so a pigeon and a pelican
    /// look about equally large when they pass.
    /// </summary>
    public static float RoomFor(float size) => MathF.Max(size / SizeOfSmallVisitor, 1);

    /// <summary>
    /// Straight toward the audience, a wide turn in front of it, and away again to the other side. It looks best this
    /// way around: a bird that flies toward us stays in one place in the picture and grows, but one that crosses the
    /// picture this close would be gone in the blink of an eye.
    /// </summary>
    /// <param name="size">Of the birds, in meters. What is as big as a pelican turns away earlier.</param>
    public Route PlanCloserLook(Vector3 from, Vector3 to, float size)
    {
        var view = stage.View;
        var ahead = Vector3.Normalize(view.Target - view.Eye);
        var aside = new Vector3(Between(-0.6f, 0.6f), Between(-0.4f, 0.3f), 0);     // never twice the same
        var closest = view.Eye + ahead * (ClosestToCamera * RoomFor(size)) + aside;
        int way = MathF.Sign(to.X - from.X);            // 1 to the right, -1 to the left
        List<Vector3> corners =
        [
            from + new Vector3(0, 1.5f, 0),
            Vector3.Lerp(from, to, 0.10f) + new Vector3(0, 3.5f, 3),
            closest + new Vector3(-5.5f * way, 0.9f, -14),
            closest + new Vector3(-2.2f * way, 0.2f, -4.5f),
            closest,
            closest + new Vector3(2.2f * way, 0.3f, -4.5f),
            closest + new Vector3(5.5f * way, 1.1f, -14),
            Vector3.Lerp(from, to, 0.90f) + new Vector3(0, 3.5f, 3),
            to + new Vector3(0, 2, 0),
        ];
        var path = Smooth(corners);
        StayAboveGround(path);
        return new Route(path);
    }

    /// <summary>A great swinging figure in the middle of the sky: once around, and twice up and down.</summary>
    void AddLoop(List<Vector3> corners, FlightPlan plan, float height, int loop, int turn)
    {
        float startAngle = rng.NextSingle() * MathF.Tau;
        for (int i = 0; i < PointsPerLoop; i++)
        {
            float angle = startAngle + turn * i * MathF.Tau / PointsPerLoop;
            corners.Add(new Vector3(
                MathF.Cos(angle) * plan.LoopWidth * Between(0.75f, 1f),
                height + MathF.Sin(angle * 2 + loop) * 2.2f + Between(-0.6f, 0.6f),
                plan.Depth + MathF.Sin(angle) * plan.LoopWidth * 0.5f));
        }
    }

    /// <summary>
    /// There, back, and there again. The turns are out of sight, and at full height, so nobody meets a tree.
    /// </summary>
    /// <param name="reach">Where they turn, in meters to the right; below zero is to the left.</param>
    static void AddFlyPast(List<Vector3> corners, float reach, float height, float depth)
    {
        corners.Add(new(0, height * 0.75f, 0));
        corners.Add(new(reach * 0.8f, height, depth * 0.25f));
        corners.Add(new(reach, height, depth * 0.65f));
        corners.Add(new(reach * 0.8f, height, depth));
        corners.Add(new(0, height, depth));
        corners.Add(new(-reach * 0.8f, height, depth));
        corners.Add(new(-reach, height, depth * 0.5f));
        corners.Add(new(-reach * 0.75f, height * 0.9f, 1));
    }

    static List<Vector3> Smooth(List<Vector3> corners)
    {
        var path = new List<Vector3>();
        for (int i = 0; i < corners.Count - 1; i++)
        {
            var before = corners[Math.Max(i - 1, 0)];
            var after = corners[Math.Min(i + 2, corners.Count - 1)];
            for (int piece = 0; piece < PiecesPerStretch; piece++)
            {
                float t = piece / (float)PiecesPerStretch;
                path.Add(Mathematics.CatmullRom(before, corners[i], corners[i + 1], after, t));
            }
        }
        path.Add(corners[^1]);
        return path;
    }

    void StayAboveGround(List<Vector3> path)
    {
        for (int i = 0; i < path.Count; i++)
        {
            float lowest = stage.Ground(path[i].X, path[i].Z) + LowestFlight;
            if (path[i].Y < lowest) path[i] = path[i] with { Y = lowest };
        }
    }

    float Between(float low, float high) => low + (high - low) * rng.NextSingle();
}
