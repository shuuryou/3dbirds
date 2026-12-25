using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Tea;

/// <summary>One lump of sugar falls into a full cup. One drop leaves it. All places are in the world.</summary>
sealed class SugarAccident(TeaService service, Random rng) : IDisposable
{
    const float Gravity = 9.8f;
    const float LumpTime = 0.24f;           // seconds from the bill to the cup
    const float DropTime = 0.9f;            // seconds that the drop is in the air
    const float DropRadius = 0.034f;
    const int SplashDrops = 14;

    readonly SnowSpray _splash = new(count: 26, Paint.Hex(0x9A5A26), glow: 0.05f, gravity: Gravity);
    Vector3? _lump;
    Vector3 _lumpVelocity;
    Vector3 _dropVelocity;
    float _dropLeft;                        // seconds until it lands
    float _time;

    public bool IsLumpFalling => _lump != null;

    /// <summary>The one that got away, while it is in the air.</summary>
    public Vector3? Drop { get; private set; }

    /// <param name="tray">From the tray to the world.</param>
    public void Begin(Vector3 from, Matrix4x4 tray)
    {
        _lump = from;
        _lumpVelocity = Throw(from, Vector3.Transform(service.Surface, tray), LumpTime);
    }

    /// <summary>Which speed takes something from here to there in so many seconds, if it falls on the way?</summary>
    static Vector3 Throw(Vector3 from, Vector3 to, float seconds) =>
        (to - from) / seconds + new Vector3(0, Gravity * seconds / 2, 0);

    /// <summary>A small splash, all of it back into the cup. All but one drop.</summary>
    void Plop(Matrix4x4 tray)
    {
        service.Plop();
        var surface = Vector3.Transform(service.Surface, tray);
        for (int i = 0; i < SplashDrops; i++)
        {
            var aside = OnCircle(rng.NextSingle() * MathF.Tau, 0.15f * rng.NextSingle());
            var velocity = aside + new Vector3(0, 1.1f + 0.8f * rng.NextSingle(), 0);
            _splash.Throw(surface, velocity, size: 0.014f, life: 0.35f);
        }
        Drop = surface;
        _dropLeft = DropTime;
        _dropVelocity = Throw(surface, Vector3.Transform(TeaService.BlotPlace, tray), DropTime);
    }

    public void Update(Matrix4x4 tray, float dt)
    {
        _time += dt;
        _splash.Update(dt);
        MoveLump(tray, dt);
        MoveDrop(dt);
    }

    void MoveLump(Matrix4x4 tray, float dt)
    {
        if (_lump is not { } lump) return;
        _lumpVelocity.Y -= Gravity * dt;
        lump += _lumpVelocity * dt;
        bool isInCup = lump.Y <= Vector3.Transform(service.Surface, tray).Y && _lumpVelocity.Y < 0;
        _lump = isInCup ? null : lump;
        if (isInCup) Plop(tray);
    }

    void MoveDrop(float dt)
    {
        if (Drop is not { } drop) return;
        _dropVelocity.Y -= Gravity * dt;
        Drop = drop + _dropVelocity * dt;
        _dropLeft -= dt;
        if (_dropLeft > 0) return;
        Drop = null;
        service.Spoil();
    }

    public void Draw(Renderer renderer)
    {
        _splash.Draw(renderer);
        if (_lump is { } lump) service.DrawLump(renderer, lump, turn: _time * 6);
        if (Drop is { } drop) TeaService.DrawDrop(renderer, drop, _dropVelocity, DropRadius);
    }

    public void Dispose() => _splash.Dispose();
}
