using System.Numerics;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>Camera position, framing and drift for a scene.</summary>
public sealed record Viewpoint
{
    const float WideScreen = 1.77f;     // 16:9 as width / height
    const float WidestAngle = 75;       // degrees; beyond this the edges look stretched

    public Vector3 Eye { get; init; } = new(0, 6.5f, 37);
    public Vector3 Target { get; init; } = new(0, 5.6f, 0);

    /// <summary>
    /// Field of view in degrees, from the top to the bottom of a 16:9 screen. Smaller is more zoomed in.
    /// </summary>
    public float Fov { get; init; } = 38;

    /// <summary>How far the camera wanders from side to side, in meters.</summary>
    public float Drift { get; init; } = 1.4f;

    /// <summary>
    /// The camera at a moment in time. Raylib wants three points of reference (where it is, what it looks at and
    /// which way is up) plus the field of view. "Perspective" makes far things small, as an eye does.
    /// </summary>
    public Camera3D CameraAt(float time, int width, int height)
    {
        var eyeDrift = new Vector3(
            MathF.Sin(time * 0.045f) * Drift,
            MathF.Sin(time * 0.033f + 1) * Drift * 0.22f,
            MathF.Cos(time * 0.039f) * Drift * 0.5f);
        // The target follows at about half the distance, so near and far things shift against each other: depth.
        var targetDrift = new Vector3(MathF.Sin(time * 0.045f) * Drift * 0.45f, 0, 0);

        float fov = FovFor(width / (float)Math.Max(height, 1));
        return new Camera3D(Eye + eyeDrift, Target + targetDrift, Vector3.UnitY, fov, CameraProjection.Perspective);
    }

    /// <summary>On squarer screens the view opens up vertically, so both sides of the scene stay visible.</summary>
    float FovFor(float aspect)
    {
        if (aspect >= WideScreen) return Fov;
        // PI / 360 turns degrees into radians and halves the angle at the same time.
        float halfWidth = MathF.Tan(Fov * MathF.PI / 360) * 1.777f;
        float fov = 2 * MathF.Atan(halfWidth / aspect) * 180 / MathF.PI;
        return MathF.Min(fov, WidestAngle);
    }
}
