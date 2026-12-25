using System.Numerics;

namespace Birds3D.Flocking;

/// <summary>
/// Cubic Hermite approach with prescribed endpoint positions and velocities. Progress runs from 0 to 1.
/// </summary>
public readonly record struct LandingCurve(
    Vector3 Start, Vector3 StartVelocity, Vector3 End, Vector3 EndVelocity, float Duration)
{
    public Vector3 PositionAt(float progress)
    {
        float t = progress;
        float t2 = t * t;
        float t3 = t2 * t;
        // Four weights that decide how much each ingredient counts at this moment.
        float start = 2 * t3 - 3 * t2 + 1;
        float startVelocity = (t3 - 2 * t2 + t) * Duration;
        float end = -2 * t3 + 3 * t2;
        float endVelocity = (t3 - t2) * Duration;
        return start * Start + startVelocity * StartVelocity + end * End + endVelocity * EndVelocity;
    }

    /// <summary>The derivative of the position: how fast and in which direction it moves.</summary>
    public Vector3 VelocityAt(float progress)
    {
        float t = progress;
        float t2 = t * t;
        float start = 6 * t2 - 6 * t;
        float startVelocity = (3 * t2 - 4 * t + 1) * Duration;
        float end = -6 * t2 + 6 * t;
        float endVelocity = (3 * t2 - 2 * t) * Duration;
        return (start * Start + startVelocity * StartVelocity + end * End + endVelocity * EndVelocity) / Duration;
    }
}
