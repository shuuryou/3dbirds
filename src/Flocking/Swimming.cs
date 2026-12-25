using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Flocking;

/// <summary>
/// Life on the water, for birds with a <see cref="Species.FlightStyle.SwimmingSpeed"/>. They come down on their heels
/// and ski to a halt, and after that they paddle about, dip their heads, and leave a wake. A place to float is a perch
/// like any other, only with <see cref="Perch.IsAfloat"/>.
/// </summary>
public sealed class Swimming(PerchMap perches, RestingBehavior resting, Random rng)
{
    // Meters
    const float LongestSki = 5.6f;
    const float ShortestSki = 1.6f;
    const float LongestTrip = 5;
    const float ShortestTrip = 1.2f;
    const float ElbowRoom = 0.85f;          // to the left and right of its way

    const float UsualTurnOnWater = 1.6f;    // see BirdAnimator: a boat turns slowly

    public static float TurningRate => UsualTurnOnWater;

    // ---- Coming down --------------------------------------------------------------------------------------

    /// <summary>
    /// The place where its heels will touch the water, in line with where it wants to end up, or null for a bird that
    /// lands on something solid. The run is as long as the other birds leave room for.
    /// </summary>
    public Vector3? Plan(Bird bird)
    {
        if (!bird.Perch.IsAfloat || bird.Species.Flight.SwimmingSpeed <= 0) return null;
        var approach = (bird.Seat - bird.Position) with { Y = 0 };
        float distance = approach.Length();
        if (distance < 0.5f) return null;
        var direction = approach / distance;

        float length = MathF.Max(ShortestSki, MathF.Min(LongestSki, distance * 0.55f));
        while (length > ShortestSki && !IsWayClear(bird, bird.Seat - direction * length, bird.Seat))
            length -= 0.5f;

        bird.SittingYaw = MathF.Atan2(direction.X, direction.Z);
        // Braking evenly from speed v to 0 takes a distance of v * t / 2. This keeps short runs slow and long ones
        // fast.
        bird.SkiSeconds = 0.85f * MathF.Sqrt(length);
        float onItsHeels = bird.Perch.Position.Y + 0.80f * bird.FootDrop;
        return (bird.Seat - direction * length) with { Y = onItsHeels };
    }

    /// <summary>The speed at which it touches the water, so that flying goes over into skiing without a jolt.</summary>
    public static Vector3 TouchDownVelocity(Bird bird, Vector3 from) =>
        (bird.Seat - from) with { Y = -0.25f } * new Vector3(2 / bird.SkiSeconds, 1, 2 / bird.SkiSeconds);

    /// <summary>Slides on over the water, sinks in, and answers whether it floats.</summary>
    public static bool Ski(Bird bird, float dt)
    {
        float progress = MathF.Min(bird.ModeTime / bird.SkiSeconds, 1);
        float left = 1 - progress;
        var from = bird.SkiFrom ?? bird.Seat;
        var place = Vector3.Lerp(from, bird.Seat, 1 - left * left);
        // As long as it is fast the water carries its feet. Then it does not any more, and it sits down.
        bird.Position = place with { Y = float.Lerp(from.Y, bird.Seat.Y, SmoothStep(0.35f, 0.95f, progress)) };
        bird.Velocity = (bird.Seat - from) with { Y = 0 } * (2 * left / bird.SkiSeconds);
        LeaveWake(bird, bird.Velocity.Length(), dt);
        return progress >= 1;
    }

    // ---- And then -----------------------------------------------------------------------------------------

    /// <summary>
    /// Brings a bird that is not at its place a little closer to it, as <see cref="RestingBehavior.Walk"/> does on
    /// land. It swims only as far as it is facing the right way, so it makes a bend instead of sliding sideways.
    /// </summary>
    public static void Paddle(Bird bird, float dt)
    {
        var toSeat = (bird.Seat - bird.Position) with { Y = 0 };
        float left = toSeat.Length();
        float wanted = 0;
        if (left > 0.02f)
        {
            var ahead = Vector3.Transform(Vector3.UnitZ, bird.Rotation);
            float facing = MathF.Max(Vector3.Dot(ahead, toSeat / left), 0);
            wanted = bird.Species.Flight.SwimmingSpeed * facing * facing * MathF.Min(0.15f + left, 1);
        }
        bird.PaddlingSpeed = EaseToward(bird.PaddlingSpeed, wanted, rate: 2, dt);
        float distance = MathF.Min(bird.PaddlingSpeed * dt, left);
        bird.Position = left > 0.02f ? bird.Position + toSeat / left * distance : bird.Seat;
        bird.Position.Y = bird.Seat.Y;
        LeaveWake(bird, bird.PaddlingSpeed, dt);
    }

    /// <summary>A wake is there at once, but it takes a while until the water has forgotten it.</summary>
    static void LeaveWake(Bird bird, float speed, float dt) =>
        bird.WakeSpeed = EaseToward(bird.WakeSpeed, speed, speed > bird.WakeSpeed ? 6 : 0.9f, dt);

    /// <summary>Look around, dip the head, turn a little, or swim to somewhere better.</summary>
    /// <param name="mayLeave">False when they are about to depart, and nobody should start something new.</param>
    public void PassTime(Bird bird, float dt, bool mayLeave)
    {
        const float stillUnderWay = 0.3f;
        if (Vector3.Distance(bird.Position, bird.Seat) > stillUnderWay) return;
        bird.IdleTimer -= dt * bird.Species.Flight.Restlessness;
        if (bird.IdleTimer > 0) return;
        bird.IdleTimer = 0.6f + 2.4f * rng.NextSingle();

        float choice = rng.NextSingle();
        if (choice < 0.35f)
            bird.HeadYawGoal = (rng.NextSingle() - 0.5f) * 2.2f;
        else if (choice < 0.47f)
            bird.Peck = 1;
        else if (choice < 0.58f)
            bird.SittingYaw += (rng.NextSingle() - 0.5f) * 1.8f;
        else if (mayLeave)
            SwimSomewhere(bird);
    }

    void SwimSomewhere(Bird bird)
    {
        bool IsGoodPlace(Perch perch)
        {
            float distance = Vector3.Distance(perch.Position, bird.Perch.Position);
            return perch.IsAfloat && distance is > ShortestTrip and < LongestTrip
                && IsWayClear(bird, bird.Perch.Position, perch.Position);
        }
        if (perches.FindFreeWhere(bird.Side, IsGoodPlace) is not { } index) return;
        perches.Release(bird);
        perches.Claim(bird, bird.Side, index);
        var way = bird.Seat - bird.Position;
        bird.SittingYaw = MathF.Atan2(way.X, way.Z);
        bird.HeadYawGoal = 0;
    }

    bool IsWayClear(Bird bird, Vector3 from, Vector3 to) =>
        resting.IsPathClear(from, to) && !perches.IsAnyoneBetween(bird, from, to, ElbowRoom);
}
