using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Saucer;

/// <summary>
/// Everything about a <see cref="FlyingSaucer"/> that is only light and dust: what it blows off the ground, what
/// glitters in its beam, the light that it throws on the car park, and the star that it turns into.
/// </summary>
sealed class SaucerEffects : IDisposable
{
    static readonly Vector3 LampColor = Hex(0xB8FFE0);

    readonly SnowSpray _dust = new(count: 120, Hex(0xB98A6C), glow: 0, gravity: 2.2f);
    readonly SnowSpray _sparkle = new(count: 90, LampColor, glow: 1.2f, gravity: -3.5f);
    readonly FlyingSaucer _saucer;
    readonly Stage _stage;
    readonly Random _rng;
    readonly int _lamp;                         // its number on Stage.Lamps

    public SaucerEffects(FlyingSaucer saucer, Stage stage, Random rng)
    {
        _saucer = saucer;
        _stage = stage;
        _rng = rng;
        _lamp = stage.Lamps.Count;
        stage.Lamps.Add(new Lamp(default, LampColor, 16, Reach: 11,
            Dimmer: _ => IsSaucerHere ? 0.30f + 0.70f * _saucer.BeamPower : 0));
    }

    public bool IsSaucerHere { get; set; }

    /// <summary>The last thing one sees of it, 0..1.</summary>
    public float Twinkle { get; set; }

    public Beat PuffOfDust() => _ =>
    {
        var below = _saucer.Position with { Y = 0.08f };
        for (int i = 0; i < 55; i++)
        {
            var outward = Mathematics.OnCircle(_rng.NextSingle() * MathF.Tau, 1);
            var up = new Vector3(0, 1.1f * _rng.NextSingle(), 0);
            _dust.Throw(below + outward * 0.9f, outward * (1.2f + 1.8f * _rng.NextSingle()) + up,
                0.02f + 0.04f * _rng.NextSingle(), 0.6f + 0.6f * _rng.NextSingle());
        }
        return true;
    };

    /// <summary>Things that are not there, in the light, going up.</summary>
    public Beat Glitter(float seconds) => dt =>
    {
        var spot = _saucer.Position
            + Mathematics.OnCircle(_rng.NextSingle() * MathF.Tau, 0.85f * MathF.Sqrt(_rng.NextSingle()));
        spot.Y = _saucer.BeamFoot + 0.1f + (spot.Y - _saucer.BeamFoot) * 0.6f * _rng.NextSingle();
        _sparkle.Throw(spot, new Vector3(0, 0.8f, 0), 0.015f + 0.025f * _rng.NextSingle(), 0.8f);
        return (seconds -= dt) <= 0;
    };

    public void Update(float dt)
    {
        _dust.Update(dt);
        _sparkle.Update(dt);
        // The higher it hovers, the further down the light has to hang to reach the ground at all.
        var below = _saucer.Position - new Vector3(0, 0.6f + 0.35f * MathF.Max(_saucer.Position.Y - 1, 0), 0);
        _stage.Lamps[_lamp] = _stage.Lamps[_lamp] with { Position = below };
    }

    public void Draw(Renderer renderer)
    {
        _dust.Draw(renderer);
        _sparkle.Draw(renderer);
    }

    public void DrawTransparent(Renderer renderer)
    {
        if (Twinkle <= 0) return;
        renderer.DrawBall(Matrix4x4.CreateScale(8 * Twinkle) * Matrix4x4.CreateTranslation(_saucer.Position),
            Vector4.One, SurfaceKind.Halo);
    }

    public void Dispose()
    {
        _dust.Dispose();
        _sparkle.Dispose();
    }
}
