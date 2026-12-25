using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Penguins;

/// <summary>
/// What a still sea does when somebody falls into it. First a crown: a ring of water that is pushed aside and up. Then
/// the hole closes, and what meets in the middle has nowhere to go but straight up. Last the rings run away.
/// </summary>
sealed class Splashes(Random rng) : IDisposable
{
    readonly SnowSpray _spray = new(count: 420, Paint.Hex(0xEAF4FC), glow: 0.16f, gravity: 9);
    readonly WaterRings _rings = new(count: 14, level: 0, Paint.Hex(0xA9CDE4));

    const float SizeOfGuest = 0.72f;        // a penguin is knee-high; it does not make a wave like a horse

    /// <param name="strength">1 for a stone, less for somebody who knows how to dive.</param>
    public void Splash(Vector3 place, float strength)
    {
        place.Y = 0;
        float power = (0.45f + 0.55f * strength) * SizeOfGuest;
        int drops = (int)(150 * strength);
        for (int i = 0; i < drops; i++)
        {
            var outward = OnCircle(rng.NextSingle() * MathF.Tau, 1);
            float up = 2.5f + 3.2f * rng.NextSingle();
            var velocity = outward * (0.9f + 0.8f * rng.NextSingle()) + new Vector3(0, up, 0);
            Throw(place + outward * 0.2f, velocity * power, largest: 0.14f * power);
        }
        for (int i = 0; i < drops / 3; i++)
        {
            var aside = OnCircle(rng.NextSingle() * MathF.Tau, 0.35f * rng.NextSingle());
            Throw(place + aside * 0.4f, (aside + new Vector3(0, 4 + 5 * rng.NextSingle(), 0)) * power,
                largest: 0.18f * power);
        }
        for (int i = 0; i < 3; i++)
            _rings.Add(place, speed: 1.0f, width: 0.15f * strength + 0.05f, life: 2.6f, delay: i * 0.28f);
    }

    void Throw(Vector3 from, Vector3 velocity, float largest) =>
        _spray.Throw(from, velocity, largest * (0.35f + 0.65f * rng.NextSingle()), 0.8f + 0.7f * rng.NextSingle());

    /// <summary>It is still wet, and the sun is out.</summary>
    public void Drip(Vector3 from)
    {
        var chance = new Vector3(rng.NextSingle() - 0.5f, rng.NextSingle() - 0.5f, rng.NextSingle() - 0.5f);
        _spray.Throw(from + chance * 0.25f, chance * 0.8f, 0.03f + 0.03f * rng.NextSingle(), 0.9f);
    }

    public void Bubble(Vector2 place)
    {
        var at = new Vector3(place.X + 0.5f * (rng.NextSingle() - 0.5f), 0, place.Y + 0.4f);
        _rings.Add(at, speed: 0.35f, width: 0.05f, life: 1.4f);
    }

    public void Update(float dt)
    {
        _spray.Update(dt);
        _rings.Update(dt);
    }

    public void Draw(Renderer renderer)
    {
        _spray.Draw(renderer);
        _rings.Draw(renderer);
    }

    public void Dispose()
    {
        _spray.Dispose();
        _rings.Dispose();
    }
}
