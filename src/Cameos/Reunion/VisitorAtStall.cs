using System.Numerics;
using Birds3D.Cameos.Saucer;
using Birds3D.Engine;
using Birds3D.Scenery;
using Raylib_cs;
using static Birds3D.Cameos.Beats;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The visitor from far away, still in the dressing gown, tries once more to buy something to drink on this planet. One
/// coin goes over the counter. One mug comes back. It has to look at that for a while.
/// </summary>
/// <param name="stall">From the stall to the world, see <see cref="MarketStall"/>.</param>
sealed class VisitorAtStall(Occasion occasion, Matrix4x4 stall, Vector3 from) : Guest(occasion)
{
    static readonly Vector3 Gold = Hex(0xE8B43A);

    // On the counter, seen from the stall
    static readonly Vector3 CoinSpot = OnCounter(0.42f, 0.12f);
    static readonly Vector3 MugStart = OnCounter(1.45f, -0.05f);
    static readonly Vector3 MugStop = OnCounter(0.60f, 0.16f);
    static readonly Vector3 SellerSpot = new(1.05f, 0, 0.05f);

    readonly Visitor _visitor = new() { Spot = from };
    readonly GullAtCounter _gull = new();
    readonly MeshBuilder _mugShape = Mug.Build(Hex(0x2F62B8));
    Mesh? _mug;
    Vector3 _mugSpot = MugStart;            // on the counter
    bool _hasMug;
    bool _isCoinThere;

    public override Vector3 Position => _visitor.HeadPosition;

    static Vector3 OnCounter(float right, float nearer) =>
        new(right, MarketStall.CounterHeight, MarketStall.CounterForward + nearer);

    Vector3 ToWorld(Vector3 inStall) => Vector3.Transform(inStall, stall);

    protected override IEnumerator<Beat> Play()
    {
        var place = ToWorld(new(0.50f, 0, MarketStall.CounterForward + 0.86f));
        yield return _visitor.WalkTo(place with { Y = Occasion.Stage.Ground(place.X, place.Z) }, speed: 1.5f);
        var counter = ToWorld(CoinSpot);
        yield return _visitor.TurnTo(YawTo(counter), 0.6f);
        OwnBusiness = counter;
        yield return Wait(0.7f);

        // It does not expect anything any more.
        _visitor.Reach = counter + new Vector3(0, 0.10f, 0);
        yield return Wait(0.9f);
        _isCoinThere = true;
        _visitor.Reach = null;
        yield return Wait(0.7f);
        _gull.BowGoal = 0.42f;                                  // a coin, in any case
        yield return Wait(1.1f);
        _isCoinThere = false;
        _gull.BowGoal = 0.1f;
        _gull.HeadYawGoal = 0.6f;
        yield return Wait(0.8f);

        // Along the counter, as in the old films.
        OwnBusiness = ToWorld(MugStart);
        yield return SlideMug(1.15f);
        _gull.HeadYawGoal = 0;
        OwnBusiness = ToWorld(MugStop);
        _visitor.HeadRollGoal = 0.32f;
        yield return Wait(1.9f);
        _visitor.HeadRollGoal = 0;
        _visitor.Blink();
        _visitor.SmileGoal = 1;
        yield return Together(LookAtUs(2.2f), Wait(2.2f));      // did you see that?
        _visitor.SmileGoal = 0;

        OwnBusiness = ToWorld(MugStop);
        _visitor.Reach = ToWorld(MugStop + new Vector3(-0.05f, 0.12f, 0));
        yield return Wait(0.8f);
        _hasMug = true;
        _visitor.Reach = InFrontOfChest;
        yield return Wait(0.6f);
        yield return _visitor.TurnTo(yaw: -0.55f, seconds: 1.2f);
        _visitor.Reach = InFrontOfChest;
        OwnBusiness = null;
        while (true)
        {
            yield return Wait(4);
            _visitor.Reach = _visitor.HeadPosition + Ahead * 0.36f - new Vector3(0, 0.12f, 0);
            yield return Wait(1.6f);
            _visitor.Reach = InFrontOfChest;
            _visitor.SmileGoal = 1;                             // not what it wanted. Better
        }
    }

    Vector3 Ahead => new(MathF.Sin(_visitor.Yaw), 0, MathF.Cos(_visitor.Yaw));

    Vector3 InFrontOfChest => _visitor.HeadPosition + Ahead * 0.50f - new Vector3(0, 0.55f, 0);

    Beat LookAtUs(float seconds) => dt =>
    {
        OwnBusiness = Occasion.Viewer;
        return (seconds -= dt) <= 0;
    };

    /// <summary>Quick at first, then friction does its work: it covers half of what is left again and again.</summary>
    Beat SlideMug(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float left = MathF.Pow(1 - MathF.Min(elapsed / seconds, 1), 2.4f);
            _mugSpot = Vector3.Lerp(MugStop, MugStart, left);
            return elapsed >= seconds;
        };
    }

    float YawTo(Vector3 point) => MathF.Atan2(point.X - _visitor.Spot.X, point.Z - _visitor.Spot.Z);

    protected override void Live(float dt)
    {
        _visitor.LookAt = Focus;
        _visitor.Update(dt);
        _visitor.LeaveTracks(Occasion.Stage);
        _gull.Update(dt);
    }

    public override void Draw(Renderer renderer)
    {
        _visitor.Draw(renderer);
        _gull.Draw(renderer, Matrix4x4.CreateTranslation(SellerSpot) * stall);
        if (_isCoinThere)
        {
            var coin = Matrix4x4.CreateScale(0.05f, 0.010f, 0.05f) * Matrix4x4.CreateTranslation(ToWorld(CoinSpot));
            renderer.DrawBall(coin, new Vector4(Gold, 1), SurfaceKind.Glossy);
        }
        var mug = _hasMug ? _visitor.RightHand - new Vector3(0, 0.06f, 0) : ToWorld(_mugSpot);
        renderer.Draw(_mug ??= _mugShape.Upload(), Matrix4x4.CreateTranslation(mug), SurfaceKind.Glossy);
    }

    public override void Dispose()
    {
        _visitor.Dispose();
        _gull.Dispose();
        if (_mug is { } mug) Raylib.UnloadMesh(mug);
        _mug = null;
    }
}
