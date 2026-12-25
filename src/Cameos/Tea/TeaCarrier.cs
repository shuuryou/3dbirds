using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Tea;

/// <summary>
/// The tortoise on its way across the lawn, with the tea on its back: where it is, how it leans, and what it looks at.
/// The things that it can do are <see cref="Beat"/>s, so a script can call them one after the other.
/// </summary>
sealed class TeaCarrier(Stage stage, Route way, Random rng) : IDisposable
{
    const float Size = 1.2f;                // meters from one end of the shell to the other: a giant tortoise

    /// <summary>Meters from the middle to the front feet, and to the hind ones.</summary>
    public const float FrontFeet = 0.37f;

    const float FootLength = 0.14f;         // meters, nails included

    readonly Tortoise _tortoise = new();
    readonly Feet _feet = new(count: 4);

    // Distances in meters, angles in radians.
    float _distance;                        // along the way
    float _yaw = YawAt(way, 0);
    float _turned;                          // 0 on the way there, PI on the way home
    float _speed;
    float _pitch;                           // nose up
    float _roll;
    float _untilBlink = 2;                  // seconds
    float _lidsLeft;                        // seconds that the eyes stay shut
    float _headYawGoal;

    public TeaService Service { get; } = new();

    public Vector3 Spot => way.PointAt(_distance);

    /// <summary>How far the nose of the whole tortoise wants to be up.</summary>
    public float LeanGoal { get; set; }

    /// <summary>See <see cref="Tortoise.NeckOut"/>.</summary>
    public float NeckGoal { get; set; } = 0.35f;
    public float HeadPitchGoal { get; set; }

    /// <summary>What it looks at, for as long as this is not null.</summary>
    public Vector3? Target { get; set; }

    /// <summary>Between 0 and 1: how much it is on its feet right now.</summary>
    public float WalkShare => _tortoise.WalkShare;

    static float YawAt(Route way, float distance)
    {
        var ahead = way.PointAt(distance + 0.3f) - way.PointAt(distance - 0.3f);
        return MathF.Atan2(ahead.X, ahead.Z);
    }

    // ---- What it can do -----------------------------------------------------------------------------------

    /// <summary>Along the way, or back along it. The feet follow from the distance, never from the time.</summary>
    public Beat WalkTo(float goal, float speed) => dt =>
    {
        float left = MathF.Abs(goal - _distance);
        int heading = MathF.Sign(goal - _distance);
        // Brakes in time: whoever stops suddenly is wearing the tea.
        float wanted = MathF.Min(speed, 0.08f + left * 1.6f);
        _speed = EaseToward(_speed, wanted, rate: 3, dt);
        float moved = MathF.Min(_speed * dt, left);
        _distance += moved * heading;
        Step(moved);
        bool hasArrived = left - moved < 0.004f;
        if (hasArrived) _speed = 0;
        return hasArrived;
    };

    void Step(float meters) => _tortoise.StepPhase = (_tortoise.StepPhase + meters / (Tortoise.StepLength * Size)) % 1;

    public Beat Extend(float neck, float seconds) => dt =>
    {
        NeckGoal = neck;
        return (seconds -= dt) <= 0;
    };

    public Beat Look(float yaw, float pitch, float seconds) => dt =>
    {
        Face(yaw, pitch);
        return (seconds -= dt) <= 0;
    };

    public Beat Blink(float seconds) => dt =>
    {
        ShutEyes();
        return (seconds -= dt) <= 0;
    };

    /// <summary>On the spot, in many small steps, and as level as a billiard table.</summary>
    public Beat TurnAround(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            float before = _turned;
            elapsed += dt;
            _turned = MathF.PI * SmoothStep(0, seconds, elapsed);
            _speed = 0.3f;
            Step((_turned - before) * 0.24f);
            if (elapsed >= seconds) _speed = 0;
            return elapsed >= seconds;
        };
    }

    /// <summary>Lifts one foot, and moves on a little: otherwise the foot would come down where it was.</summary>
    public void StepOver(int leg, float height, float meters)
    {
        _tortoise.Lift(leg, height);
        _distance += meters;
    }

    /// <summary>Looks straight ahead relative to its shell, or that much to the left and up.</summary>
    public void Face(float yaw, float pitch)
    {
        Target = null;
        _headYawGoal = yaw;
        HeadPitchGoal = pitch;
    }

    public void ShutEyes() => _lidsLeft = MathF.Max(_lidsLeft, 0.1f);

    // ---- Every frame --------------------------------------------------------------------------------------

    public void Update(float dt)
    {
        MoveBody(dt);
        MoveHead(dt);
        _tortoise.Reshape();
        LeaveTracks();
    }

    void LeaveTracks()
    {
        var place = Matrix4x4.CreateScale(Size) * Carriage(leans: false);
        _feet.StandAt(stage, Spot);
        for (int leg = 0; leg < 4; leg++)
            _feet.Put(stage, leg, Vector3.Transform(_tortoise.Sole(leg), place), _yaw, PrintShape.Tortoise, FootLength);
    }

    void MoveBody(float dt)
    {
        _yaw += MathF.IEEERemainder(YawAt(way, _distance) + _turned - _yaw, MathF.Tau) * (1 - MathF.Exp(-6 * dt));
        _pitch = EaseToward(_pitch, LeanGoal, rate: 4.5f, dt);
        float walking = SmoothStep(0, 0.25f, _speed);
        _tortoise.WalkShare = EaseToward(_tortoise.WalkShare, walking, rate: 7, dt);
        // Over the foot that is on the ground, to the left and to the right.
        _roll = 0.030f * MathF.Sin(_tortoise.StepPhase * MathF.Tau) * _tortoise.WalkShare;
    }

    void MoveHead(float dt)
    {
        if (Target is { } point) AimHead(point);
        _tortoise.NeckOut = EaseToward(_tortoise.NeckOut, NeckGoal, NeckGoal < _tortoise.NeckOut ? 9 : 3, dt);
        _tortoise.HeadYaw = EaseToward(_tortoise.HeadYaw, _headYawGoal, rate: 3.6f, dt);
        // With every step it nods a little, as if it agreed with itself.
        float nod = 0.05f * MathF.Sin(_tortoise.StepPhase * MathF.Tau * 2) * _tortoise.WalkShare;
        _tortoise.HeadPitch = EaseToward(_tortoise.HeadPitch, HeadPitchGoal + nod, rate: 4, dt);

        _untilBlink -= dt;
        if (_untilBlink <= 0)
        {
            _untilBlink = 2.5f + 3 * rng.NextSingle();
            _lidsLeft = 0.22f;
        }
        _lidsLeft -= dt;
        _tortoise.EyesOpen = EaseToward(_tortoise.EyesOpen, _lidsLeft > 0 ? 0 : 1, rate: 13, dt);
    }

    void AimHead(Vector3 point)
    {
        const float furthest = 2.25f;       // radians; it can look at its own back
        var way = point - Vector3.Transform(_tortoise.Head, BodyPlace);
        float yaw = MathF.IEEERemainder(MathF.Atan2(way.X, way.Z) - _yaw, MathF.Tau);
        float flat = new Vector2(way.X, way.Z).Length();
        _headYawGoal = Math.Clamp(yaw, -furthest, furthest);
        HeadPitchGoal = Math.Clamp(MathF.Atan2(way.Y, flat), -0.7f, 0.7f);
    }

    // ---- Where everything is ------------------------------------------------------------------------------

    /// <summary>Everything that the shell does, in meters: lean, turn, and be somewhere.</summary>
    Matrix4x4 Carriage(bool leans)
    {
        var hips = new Vector3(0, 0.35f * Size, 0);
        var lean = leans
            ? Matrix4x4.CreateTranslation(-hips) * Matrix4x4.CreateFromYawPitchRoll(0, -_pitch, _roll)
                * Matrix4x4.CreateTranslation(hips)
            : Matrix4x4.Identity;
        return lean * Matrix4x4.CreateRotationY(_yaw) * Matrix4x4.CreateTranslation(Spot);
    }

    Matrix4x4 BodyPlace => Matrix4x4.CreateScale(Size) * Carriage(leans: true);

    /// <summary>From the tray to the world.</summary>
    public Matrix4x4 TrayPlace =>
        Matrix4x4.CreateScale(TeaService.Scale) * Matrix4x4.CreateTranslation(0, Tortoise.Top * Size + 0.012f, 0)
        * Carriage(leans: true);

    public void Draw(Renderer renderer)
    {
        _tortoise.Draw(renderer, BodyPlace, Matrix4x4.CreateScale(Size) * Carriage(leans: false));
        Service.Draw(renderer, TrayPlace);
    }

    public void Dispose()
    {
        _tortoise.Dispose();
        Service.Dispose();
    }
}
