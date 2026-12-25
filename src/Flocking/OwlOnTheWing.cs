using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species.Families;

namespace Birds3D.Flocking;

/// <summary>
/// An owl that hunts. It flies the same great round again and again, low and without a sound, and is out of sight for
/// most of it, so that one is never quite sure.
/// </summary>
public sealed class OwlOnTheWing : SoloBird
{
    readonly Func<float, Vector3> _path;
    readonly float _roundSeconds;
    float _time;

    /// <param name="path">Its place at a share of the round, from 0 to 1. The end has to meet the beginning.</param>
    /// <param name="roundSeconds">How long one round takes.</param>
    /// <param name="start">The share of the round at which we meet it.</param>
    public OwlOnTheWing(Stage stage, Func<float, Vector3> path, float roundSeconds, float start, Random rng)
        : base(stage, Owls.BarnOwl, rng)
    {
        _path = path;
        _roundSeconds = roundSeconds;
        _time = start * roundSeconds;
        Appear(PlaceAt(_time), yaw: 0);
        Bird.Enter(BirdMode.Fly);
        Bird.FlyingBlend = Bird.WingOpenness = 1;
        Follow();
    }

    public override void Update(float dt)
    {
        _time += dt;
        base.Update(dt);
        Follow();
    }

    /// <summary>
    /// Three places close together tell everything: the difference between two is the speed, and how that changes is
    /// the pull in a curve. The animator leans the bird into the curve by it.
    /// </summary>
    void Follow()
    {
        const float step = 0.1f;            // seconds
        var before = PlaceAt(_time - step);
        var now = PlaceAt(_time);
        var after = PlaceAt(_time + step);
        Bird.Position = now;
        Bird.Velocity = (after - before) / (2 * step);
        Bird.Acceleration = (after - 2 * now + before) / (step * step);
    }

    Vector3 PlaceAt(float time) => _path((time / _roundSeconds % 1 + 1) % 1);
}
