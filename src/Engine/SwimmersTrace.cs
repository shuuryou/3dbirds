using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Flocking;

namespace Birds3D.Engine;

/// <summary>
/// What a flock that swims does to the lake: a <see cref="Wake"/> behind everyone who is on it, and drops flying up in
/// front of the heels of whoever is just coming down.
/// </summary>
sealed class SwimmersTrace(Stage stage, Flock flock) : IDisposable
{
    const float DropsPerSecond = 46;        // for one bird at full speed
    const float FullSpeed = 5;              // meters per second

    readonly SnowSpray _spray = new(count: 320, Paint.Hex(0xE4EEF2), glow: 0.12f, gravity: 7);
    readonly Random _rng = new(flock.Birds.Count);

    public void Update(float dt)
    {
        foreach (var bird in flock.Birds)
        {
            if (!bird.IsOnWater) continue;
            stage.Wakes.Add(bird.Wake);
            if (bird.Mode == BirdMode.Ski) ThrowDrops(bird, dt);
        }
        _spray.Update(dt);
    }

    void ThrowDrops(Bird bird, float dt)
    {
        float speed = bird.Velocity.Length();
        // Less than one drop per frame is a chance of one drop.
        if (_rng.NextSingle() > DropsPerSecond * dt * speed / FullSpeed) return;
        var ahead = bird.Velocity / MathF.Max(speed, 0.01f);
        var aside = new Vector3(-ahead.Z, 0, ahead.X) * (_rng.Next(2) * 2 - 1);
        var heels = bird.Position with { Y = bird.Perch.Position.Y } + (ahead * 0.35f + aside * 0.12f) * bird.Size;
        var velocity = ahead * speed * 0.65f
            + aside * (0.4f + 0.9f * _rng.NextSingle())
            + new Vector3(0, 1.0f + 1.3f * _rng.NextSingle(), 0);
        _spray.Throw(heels, velocity, size: 0.03f + 0.05f * _rng.NextSingle(), life: 0.5f + 0.4f * _rng.NextSingle());
    }

    public void Draw(Renderer renderer) => _spray.Draw(renderer);

    public void Dispose() => _spray.Dispose();
}
