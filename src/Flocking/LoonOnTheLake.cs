using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Flocking;

/// <summary>
/// A loon that has the far end of the lake to itself. It paddles a little, looks around, and goes under without a
/// sound. Where it comes up again is nobody's business.
/// </summary>
public sealed class LoonOnTheLake : SoloBird
{
    // Seconds
    const float GoingDown = 0.9f;
    const float ComingUp = 0.7f;
    const float DiveDepth = 0.9f;           // body lengths; enough to be gone

    readonly Stage _stage;
    readonly Random _rng;
    readonly Vector3 _middle;
    readonly Vector2 _reach;
    float _untilDive;
    float _untilNextIdea = 2;
    float? _sinceDive;
    float _breath;                          // how long this dive will take

    /// <param name="middle">Of its part of the lake, on the surface.</param>
    /// <param name="reach">How far that goes, to the side and to the back, in meters.</param>
    public LoonOnTheLake(Stage stage, Vector3 middle, Vector2 reach, Random rng)
        : base(stage, Loons.CommonLoon, rng)
    {
        (_stage, _rng, _middle, _reach) = (stage, rng, middle, reach);
        _untilDive = 9 + 8 * rng.NextSingle();
        Appear(middle, yaw: 1.2f);
        FloatAt(middle);
        Bird.Position = Bird.Seat;
    }

    bool IsUnderWater => _sinceDive is { } time && time > GoingDown && time < _breath;

    void FloatAt(Vector3 place) => Bird.Perch = new Perch(place, Vector3.UnitY) { IsAfloat = true };

    Vector3 SomewhereElse() => _middle + new Vector3(
        (2 * _rng.NextSingle() - 1) * _reach.X, 0, (2 * _rng.NextSingle() - 1) * _reach.Y);

    public override void Update(float dt)
    {
        if (_sinceDive is { } time) Dive(time, dt);
        else Loiter(dt);
        base.Update(dt);
        if (!IsUnderWater) _stage.Wakes.Add(Bird.Wake);
    }

    void Loiter(float dt)
    {
        Swimming.Paddle(Bird, dt);
        _untilDive -= dt;
        _untilNextIdea -= dt;
        if (_untilDive < 0)
        {
            _sinceDive = 0;
            _breath = 5 + 6 * _rng.NextSingle();
            return;
        }
        if (_untilNextIdea > 0) return;
        _untilNextIdea = 2 + 4 * _rng.NextSingle();
        Bird.HeadYawGoal = (_rng.NextSingle() - 0.5f) * 2;
        if (_rng.NextSingle() < 0.45f) SwimTo(Vector3.Lerp(Bird.Perch.Position, SomewhereElse(), 0.4f));
    }

    void SwimTo(Vector3 place)
    {
        FloatAt(place);
        var way = place - Bird.Position;
        Bird.SittingYaw = MathF.Atan2(way.X, way.Z);
        Bird.HeadYawGoal = 0;
    }

    void Dive(float time, float dt)
    {
        bool wasUnderWater = IsUnderWater;
        _sinceDive = time + dt;
        Bird.HeadYawGoal = 0;
        Bird.WakeSpeed = 0;
        if (IsUnderWater && !wasUnderWater)
        {
            FloatAt(SomewhereElse());
            Bird.Position = Bird.Seat;
        }
        if (_sinceDive < _breath + ComingUp) return;
        _sinceDive = null;
        _untilDive = 14 + 16 * _rng.NextSingle();
    }

    /// <summary>Nose down on the way in, level on the way out. The water hides whatever is below it.</summary>
    public override void Draw(Renderer renderer)
    {
        if (IsUnderWater) return;
        float down = 0;
        float noseDown = 0;
        if (_sinceDive is { } time)
        {
            bool isGoingDown = time <= GoingDown;
            down = isGoingDown
                ? SmoothStep(0.25f * GoingDown, GoingDown, time)
                : SmoothStep(_breath + ComingUp, _breath, time);
            noseDown = isGoingDown ? 1.25f * SmoothStep(0, 0.7f * GoingDown, time) : -0.25f * down;
        }
        var transform = Matrix4x4.CreateRotationX(noseDown) * Bird.Transform
            * Matrix4x4.CreateTranslation(0, -down * DiveDepth * Bird.Size, 0);
        renderer.DrawBird(Bird.Species, transform, Bird.Pose, Bird.WingRig);
    }
}
