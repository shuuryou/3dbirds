using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Flocking;

/// <summary>
/// Poses a bird to match what it is doing: beats the wings, opens and folds them, turns the head and tilts the body.
/// Nothing jumps; every value eases toward its goal.
/// </summary>
public sealed class BirdAnimator(Stage stage, Random rng)
{
    public void Animate(Bird bird, float dt)
    {
        // 0 at the start of a landing, 1 at touchdown.
        float landing = bird.Mode == BirdMode.Land ? bird.ModeTime / bird.Curve.Duration : 0;
        BeatWings(bird, landing, dt);
        BlendPose(bird, landing, dt);
        TurnBody(bird, landing, dt);
        BirdTracks.Follow(bird, stage);
    }

    // ---- Wings --------------------------------------------------------------------------------------------

    void BeatWings(Bird bird, float landing, float dt)
    {
        var flight = bird.Species.Flight;
        bool isInAir = bird.Mode is not BirdMode.Perched;
        float beatsPerSecond = flight.WingbeatsPerSecond;
        float power = isInAir ? 1 : 0;
        float openness = isInAir ? 1 : 0;

        if (bird.Mode == BirdMode.Launch)
        {
            beatsPerSecond *= 1.25f;
            power = 1.15f;
        }
        else if (bird.Mode == BirdMode.Ski)
        {
            // Wings up as sails at first. When there is no speed left to get rid of, they go away.
            float progress = bird.ModeTime / bird.SkiSeconds;
            power = 0.8f * (1 - progress);
            openness = progress < 0.75f ? 1 : 0;
        }
        else if (bird.Mode == BirdMode.Land && landing > 0.6f)
        {
            beatsPerSecond *= 1.2f;         // braking
            power = 1.1f;
        }
        else if (bird.Mode is BirdMode.Fly or BirdMode.Land)
        {
            if (flight.Bounding > 0) (power, openness) = Bound(bird, dt);
            if (flight.Gliding > 0 && Glide(bird, dt)) power = 0.06f;
        }

        // Nobody beats at exactly the same rate, or the flock would soon look like one machine.
        float ownRate = 0.94f + 0.12f * (bird.Character % 1);
        bird.FlapPhase = (bird.FlapPhase + dt * beatsPerSecond * MathF.Tau * ownRate) % MathF.Tau;
        bird.FlapPower = EaseToward(bird.FlapPower, power, isInAir ? 9 : 14, dt);
        bird.WingOpenness = EaseToward(bird.WingOpenness, openness, 13, dt);
    }

    /// <summary>Flap, close, drop a little, flap again: the bouncing flight of small birds.</summary>
    static (float Power, float Openness) Bound(Bird bird, float dt)
    {
        bird.BoundPhase = (bird.BoundPhase + dt * 1.15f) % 1;
        bool isClosed = bird.BoundPhase is > 0.20f and < 0.44f;
        float closed = isClosed ? bird.Species.Flight.Bounding : 0;
        return (1 - closed, 1 - closed * 0.85f);
    }

    /// <summary>Switches between flapping and gliding now and then; slow flappers do each for longer.</summary>
    bool Glide(Bird bird, float dt)
    {
        var flight = bird.Species.Flight;
        bird.GlideTimer -= dt;
        if (bird.GlideTimer <= 0)
        {
            bird.IsGliding = !bird.IsGliding;
            float share = bird.IsGliding ? flight.Gliding : 1 - flight.Gliding;
            bird.GlideTimer = share * (2.2f + 2 * rng.NextSingle()) * 7 / (flight.WingbeatsPerSecond + 2);
        }
        return bird.IsGliding;
    }

    // ---- Body ---------------------------------------------------------------------------------------------

    static void BlendPose(Bird bird, float landing, float dt)
    {
        float flying = bird.Mode switch
        {
            BirdMode.Perched or BirdMode.Ski => 0,
            BirdMode.Hop => 0.25f,
            BirdMode.Tumble => 0.4f,
            _ => landing < 0.82f ? 1 : 0,
        };
        // The mesh for feeding and the one for flying only meet in the standing pose: first the head has to come up.
        if (bird.IsHeadDown) flying = 0;
        bird.FlyingBlend = EaseToward(bird.FlyingBlend, flying, bird.IsLarge ? 4 : 8, dt);
        MoveHeadAndLeg(bird, dt);
        bird.HeadYaw = EaseToward(bird.HeadYaw, bird.HeadYawGoal, 14, dt);
        bird.Peck = MathF.Max(0, bird.Peck - dt * 1.9f);
    }

    /// <summary>For birds that feed upside down or rest a leg; for all others everything here stays 0.</summary>
    static void MoveHeadAndLeg(Bird bird, float dt)
    {
        bool isStanding = bird.Mode == BirdMode.Perched;
        bird.FeedingLeft = isStanding ? MathF.Max(0, bird.FeedingLeft - dt) : 0;
        float headDown = bird.FeedingLeft > 0 ? 1 : 0;
        bird.Feeding = EaseToward(bird.Feeding, headDown, isStanding ? 3.5f : 16, dt);
        float legUp = isStanding && bird.RestsLeg && bird.WalkShare < 0.1f ? 1 : 0;
        bird.OnOneLeg = EaseToward(bird.OnOneLeg, legUp, 5, dt);
    }

    /// <summary>
    /// A quaternion is a rotation stored as four numbers. Three separate angles would do for a fixed pose, but going
    /// from one set of angles to another makes the bird wobble or swing the long way around. Slerp ("spherical lerp")
    /// between two quaternions always takes the shortest, even turn.
    /// </summary>
    static void TurnBody(Bird bird, float landing, float dt)
    {
        var goal = bird.Mode is BirdMode.Perched or BirdMode.Tumble
            ? Quaternion.CreateFromAxisAngle(Vector3.UnitY, bird.SittingYaw)
            : bird.Mode == BirdMode.Ski ? LeanBack(bird)
            : AttitudeInAir(bird, landing);
        float rate = bird.Mode switch
        {
            BirdMode.Perched => bird.Perch.IsAfloat ? Swimming.TurningRate : 7,
            BirdMode.Fly => bird.IsLarge ? 3.5f : 6.5f,
            _ => 8,
        };
        float share = 1 - MathF.Exp(-rate * dt);
        // Rounding errors add up over thousands of frames; Normalize keeps it a pure rotation.
        bird.Rotation = Quaternion.Normalize(Quaternion.Slerp(bird.Rotation, goal, share));
    }

    /// <summary>The way a water-skier does, until the speed is gone.</summary>
    static Quaternion LeanBack(Bird bird)
    {
        float lean = 0.62f * SmoothStep(1, 0.45f, bird.ModeTime / bird.SkiSeconds);
        return Quaternion.CreateFromYawPitchRoll(bird.SittingYaw, -lean, 0);
    }

    /// <summary>Faces the way it moves, nose up when climbing, and leans into the turns.</summary>
    static Quaternion AttitudeInAir(Bird bird, float landing)
    {
        var velocity = bird.Velocity;
        var level = new Vector3(velocity.X, 0, velocity.Z);
        float levelSpeed = level.Length();
        float yaw = levelSpeed > 0.4f ? MathF.Atan2(velocity.X, velocity.Z) : bird.SittingYaw;
        float pitch = MathF.Atan2(velocity.Y, MathF.Max(levelSpeed, 1.5f)) * 0.75f;

        if (bird.Mode == BirdMode.Land)
        {
            pitch = PitchWhileLanding(pitch, landing, staysUp: bird.SkiFrom != null);
            if (landing > 0.85f) yaw = bird.SittingYaw;
        }
        if (bird.Mode == BirdMode.Hop)
        {
            yaw = bird.SittingYaw;
            pitch = 0.1f;
        }

        float bank = 0;
        if (bird.Mode is BirdMode.Fly or BirdMode.Launch && levelSpeed > 1)
        {
            var right = new Vector3(-level.Z, 0, level.X) / levelSpeed;
            bank = Math.Clamp(Vector3.Dot(bird.Acceleration, right) / 14f, -0.95f, 0.95f);
        }
        return Quaternion.CreateFromYawPitchRoll(yaw, -pitch, bank);
    }

    /// <summary>Levels out, then flares: chest up to brake with the wings, and down again to stand.</summary>
    /// <param name="staysUp">For whoever goes on to ski, and does not stand up yet.</param>
    static float PitchWhileLanding(float pitch, float landing, bool staysUp)
    {
        float levelOut = 1 - Math.Clamp((landing - 0.4f) / 0.3f, 0, 1);
        float flareStart = Math.Clamp((landing - 0.55f) / 0.25f, 0, 1);
        float flareEnd = staysUp ? 1 : 1 - Math.Clamp((landing - 0.86f) / 0.14f, 0, 1);
        return pitch * levelOut + flareStart * flareEnd * 0.7f;
    }
}
