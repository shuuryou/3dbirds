using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Moose;

/// <summary>
/// A goose that has found a jetty. That it is warm, and looks round now and then, is no reason to get off.
/// </summary>
/// <param name="seat">Asks the antler where it is now, in the world.</param>
sealed class AntlerPassenger(Bird bird, Func<Vector3> seat)
{
    const float FlightSeconds = 2.1f;

    float _aboard;                          // seconds since it sat down

    public Vector3 Position => bird.Position;
    public bool IsAboard { get; private set; }

    public void SetOff()
    {
        bird.IsUnderOrders = true;
        bird.HeadYawGoal = 0;
        bird.FlyTo(seat());
        // Without hurry, and from above, or it would come in through the nose.
        bird.Curve = bird.Curve with { Duration = FlightSeconds, EndVelocity = new(0, -1.6f, 0) };
    }

    /// <summary>Whoever moves the perch moves the bird; on the way there the end of its path moves along.</summary>
    /// <param name="yaw">Which way the antlers point, in radians.</param>
    public void Update(float yaw, float dt)
    {
        if (bird.Mode == BirdMode.Land)
        {
            bird.Curve = bird.Curve with { End = seat() + new Vector3(0, bird.FootDrop, 0) };
            return;
        }
        if (bird.Mode != BirdMode.Perched) return;
        IsAboard = true;
        _aboard += dt;
        bird.Perch = new Perch(seat(), Vector3.UnitY);
        bird.Position = bird.Seat;
        bird.SittingYaw = Mathematics.EaseToward(bird.SittingYaw, yaw, rate: 2, dt);
        // To the left, to the right: the view is lovely from here.
        bird.HeadYawGoal = MathF.Round(1.4f * MathF.Sin(_aboard * 0.8f + bird.Character)) * 0.9f;
    }
}
