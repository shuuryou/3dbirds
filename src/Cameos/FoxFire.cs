using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// What becomes of snow when the right fox sweeps it up: sparks that forget to come down, and above them a stretch of
/// <see cref="Aurora"/> that burns brighter, from where the sweeping began to where the fox is now. Until then the sky
/// is unusually quiet: a light only looks bright after the dark.
/// </summary>
sealed class FoxFire(Stage stage, Random rng) : ITailMagic
{
    const float BrightestFlare = 2.0f;
    const float Hushed = 0.30f;             // of its usual brightness, while the fox is still busy
    const float HushingRate = 0.35f;        // slowly, so that nobody sees it being turned down
    const float KindlingRate = 0.75f;       // how quickly it flares up and dies down, see Mathematics.EaseToward

    readonly SnowSpray _sparks = new(count: 260, Hex(0x7CFFB4), glow: 1.8f, gravity: -2.2f);
    readonly Look _quietLook = stage.Look;  // what the sky was like before all this
    float _flare;                           // 0..1
    float _hush;                            // 0..1

    bool _isBurning;
    bool _hasBegun;

    // The stretch of the sky, as Aurora counts it.
    float _from;
    float _to;

    public Vector3 Wonder => new(0, 60, -150);

    public void Begin(Vector3 place)
    {
        _isBurning = _hasBegun = true;
        _from = SkyAbove(place);
    }

    public void Follow(Vector3 fox) => _to = SkyAbove(fox);

    /// <summary>In the end it burns all over.</summary>
    public void SpreadOut(float direction) => _to = direction * 1.2f;
    public void End() => _isBurning = false;

    /// <summary>The part of the sky that the viewer sees above a place on the ground.</summary>
    float SkyAbove(Vector3 place) => (place.X - stage.View.Eye.X) / (stage.View.Eye.Z - place.Z);

    public void ThrowSpark(Vector3 from, Vector3 velocity)
    {
        float chance = rng.NextSingle();
        _sparks.Throw(from, velocity, 0.020f + 0.030f * chance, life: 2.0f + 1.2f * chance);
    }

    public void Update(float dt)
    {
        _sparks.Update(dt);
        _flare = Mathematics.EaseToward(_flare, _isBurning ? 1 : 0, KindlingRate, dt);
        _hush = _hasBegun
            ? Mathematics.EaseToward(_hush, 0, KindlingRate, dt)
            : Mathematics.EaseToward(_hush, 1, HushingRate, dt);
        stage.Look = _flare + _hush > 0.01f && _quietLook.Aurora is { } aurora
            ? _quietLook with { Aurora = Kindle(aurora) }
            : _quietLook;
    }

    /// <summary>The whole sky joins in a little; the stretch behind the fox does most of it.</summary>
    Aurora Kindle(Aurora aurora) => aurora with
    {
        Brightness = aurora.Brightness * float.Lerp(1, Hushed, _hush) * (1 + 0.9f * _flare),
        Flare = BrightestFlare * _flare,
        FlareFrom = MathF.Min(_from, _to),
        FlareTo = MathF.Max(_from, _to),
    };

    public void Draw(Renderer renderer) => _sparks.Draw(renderer);

    public void Dispose() => _sparks.Dispose();
}
