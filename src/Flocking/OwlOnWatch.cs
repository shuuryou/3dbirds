using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species.Families;

namespace Birds3D.Flocking;

/// <summary>
/// An owl that sits. Now and then it turns its head, slowly, and further than seems right: an owl cannot move its
/// eyes, so nature gave it twice as many bones in the neck as we have.
/// </summary>
public sealed class OwlOnWatch : SoloBird
{
    const float FurthestTurn = 3.3f;        // radians; a little more than straight behind it
    const float TurningSpeed = 1.5f;        // radians per second

    readonly Random _rng;
    float _headYaw;
    float _headYawGoal;
    float _untilNextLook = 3;
    float _wings;

    /// <param name="yaw">Which way it faces, in radians: 0 is toward the viewer.</param>
    public OwlOnWatch(Stage stage, Vector3 feet, float yaw, Random rng) : base(stage, Owls.BarnOwl, rng)
    {
        _rng = rng;
        Appear(feet, yaw);
    }

    /// <summary>While it is set, the owl looks at that point and nowhere else.</summary>
    public Vector3? Stare { get; set; }

    /// <summary>1 spreads the wings, as an owl does to look twice as large. 0 folds them.</summary>
    public float WingsGoal { get; set; }

    /// <summary>True once its head has arrived where it was going.</summary>
    public bool IsLooking => MathF.Abs(_headYaw - _headYawGoal) < 0.05f;

    public override void Update(float dt)
    {
        ChooseWhereToLook(dt);
        float step = TurningSpeed * dt;
        _headYaw += Math.Clamp(_headYawGoal - _headYaw, -step, step);
        Bird.HeadYawGoal = _headYaw;
        base.Update(dt);

        // The animator folds the wings of every bird that sits. This one has reasons to open them.
        _wings = Mathematics.EaseToward(_wings, WingsGoal, rate: 9, dt);
        Bird.WingOpenness = _wings;
        Bird.FlapPower = 0.45f * _wings;
        Bird.FlapPhase = MathF.Tau / 4;
    }

    void ChooseWhereToLook(float dt)
    {
        if (Stare is { } point)
        {
            float direction = MathF.Atan2(point.X - Position.X, point.Z - Position.Z) - Bird.SittingYaw;
            _headYawGoal = Math.Clamp(MathF.IEEERemainder(direction, MathF.Tau), -FurthestTurn, FurthestTurn);
            _untilNextLook = 2;
            return;
        }
        _untilNextLook -= dt;
        if (_untilNextLook > 0) return;
        _untilNextLook = 4 + 6 * _rng.NextSingle();
        // Mostly somewhere in front, and one time in three over its own shoulder.
        float reach = _rng.NextSingle() < 0.33f ? 2.8f : 1.0f;
        _headYawGoal = (_rng.NextSingle() * 2 - 1) * reach;
    }
}
