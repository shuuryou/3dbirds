using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;

namespace Birds3D.Cameos.Honeymoon;

/// <summary>
/// How a boat lies in the water, and what happens if somebody sits down in it. Archimedes: it sinks until it has pushed
/// aside its own weight in water. So a passenger lets it down by a fixed amount, and one who sits in front, or on one
/// side, tilts it as well. It does not go there at once but bobs, like a weight on a spring, because that is what water
/// is.
/// </summary>
sealed class FloatingBoat(float waterLevel, float lane)
{
    const float BobsPerSecond = 0.75f;
    const float Damping = 0.28f;            // 0 bobs forever, 1 not at all
    const float SizeOfGull = 0.6f;          // meters; a large one, which is what weights are counted in
    const float DownPerWeight = 0.041f;     // meters
    const float PitchPerWeight = 0.0060f;   // radians, for every meter in front of the middle
    const float RollPerWeight = 0.035f;     // radians, for every meter beside the middle
    const float FounderSpeed = 0.40f;       // meters per second

    float _speed;
    Vector3 _tilt;                          // how it lies now: meters up, radians nose down, radians of roll
    Vector3 _tiltSpeed;
    Vector3 _tiltGoal;
    float? _bed;                            // the depth at which it lands, once it has given up floating
    float _time;

    /// <summary>1 if it goes to the right, -1 to the left.</summary>
    public int Heading { get; set; } = 1;
    public float X { get; set; }

    /// <summary>What the gondolier is aiming for, in meters per second.</summary>
    public float SpeedGoal { get; set; }

    /// <summary>An extra push from the oar, that comes and goes with every stroke.</summary>
    public float Surge { get; set; }

    /// <summary>Lifts it off the bed for a moment, in meters.</summary>
    public float Lift { get; set; }

    public float WaterLevel => waterLevel;
    public float Lane => lane;
    public Vector3 Velocity => new(Heading * _speed, 0, 0);
    public bool IsFoundering => _bed != null;
    public bool IsOnBed => _bed is { } bed && _tilt.X <= bed + 0.01f;

    /// <summary>From the boat (bow toward +Z, water at Y = 0) to the world.</summary>
    public Matrix4x4 Placement =>
        Matrix4x4.CreateFromYawPitchRoll(0, _tilt.Y, _tilt.Z)
        * Matrix4x4.CreateRotationY(Heading * MathF.PI / 2)
        * Matrix4x4.CreateTranslation(X, waterLevel + _tilt.X + Lift, lane);

    public Vector3 ToWorld(Vector3 onBoat) => Vector3.Transform(onBoat, Placement);

    /// <param name="seat">Where on the boat.</param>
    /// <param name="size">Of the bird, in meters. The larger, the heavier.</param>
    public void TakeOnBoard(Vector3 seat, float size)
    {
        float weight = size / SizeOfGull;
        _tiltGoal += new Vector3(-DownPerWeight, PitchPerWeight * seat.Z, -RollPerWeight * seat.X) * weight;
        // They do not lower themselves into it. They land.
        _tiltSpeed += new Vector3(-0.17f, 0.014f * seat.Z, -0.11f * seat.X) * weight;
    }

    /// <summary>
    /// The water has come over the rim. From then on nothing is pushed aside any more, and it goes down: level, and at
    /// an even speed, as a boat of good family should. The lagoon is only a few meters deep.
    /// </summary>
    /// <param name="bed">The height at which it comes to rest, in meters; below zero.</param>
    public void Founder(float bed) => _bed = bed;

    public void Update(float dt)
    {
        _time += dt;
        _speed = Mathematics.EaseToward(_speed, SpeedGoal * (1 + Surge), rate: 1.6f, dt);
        X += Heading * _speed * dt;
        if (_bed is { } bed)
        {
            float share = 1 - MathF.Exp(-1.2f * dt);
            var level = new Vector3(0, 0, 0.02f * MathF.Sin(_time * 1.3f));
            float down = MathF.Max(_tilt.X - FounderSpeed * dt, bed);
            _tilt = Vector3.Lerp(_tilt, level, share) with { X = down };
            return;
        }
        // The spring pulls harder the further it is from its goal; the damping works against the speed.
        const float stiffness = BobsPerSecond * MathF.Tau;
        var waves = new Vector3(0.020f * MathF.Sin(_time * 1.7f), 0.008f * MathF.Sin(_time * 1.3f),
            0.022f * MathF.Sin(_time * 1.1f));
        var pull = (_tiltGoal + waves - _tilt) * stiffness * stiffness;
        _tiltSpeed += (pull - _tiltSpeed * 2 * Damping * stiffness) * dt;
        _tilt += _tiltSpeed * dt;
    }

    /// <summary>How far the lowest part of the rim is above the water, in meters.</summary>
    public float Freeboard => Gondola.Rim(0) + _tilt.X;
}
