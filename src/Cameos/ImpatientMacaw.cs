using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Species;
using Birds3D.Species.Families;

namespace Birds3D.Cameos;

/// <summary>
/// A macaw that can do something the flock cannot: lift a foot. Macaws do that all the time, and most of them are
/// left-footed.
/// </summary>
public sealed class ImpatientMacaw(Stage stage, Random rng) : SoloBird(stage, Parrots.ScarletMacaw, rng)
{
    float _footUp;
    float _wag;

    /// <summary>1 holds the left foot up beside its head.</summary>
    public float FootGoal { get; set; }

    /// <summary>Radians through the wave of that foot; it goes to and fro once per full turn.</summary>
    public float WavePhase { get; set; }

    public override void Update(float dt)
    {
        if (!IsHere) return;
        base.Update(dt);
        _footUp = Mathematics.EaseToward(_footUp, FootGoal, rate: 11, dt);
        _wag = MathF.Sin(WavePhase);
    }

    /// <summary>
    /// A step while walking moves a foot (forward, up) in body lengths. Nobody said how high a step may be.
    /// </summary>
    protected override Gait Gait =>
        new() { LeftFoot = new Vector2(0.44f + 0.14f * _wag, 0.58f - 0.12f * _wag) * _footUp };
}
