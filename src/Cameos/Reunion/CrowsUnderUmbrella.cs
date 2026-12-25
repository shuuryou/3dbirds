using System.Numerics;
using Birds3D.Cameos.Rain;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Species.Families;
using Raylib_cs;
using static Birds3D.Cameos.Beats;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The umbrella has come all the way from the rainy town, and the crow is still on it. It lands in the snow beside the
/// hot drinks. A second crow has been to the counter in the meantime: one mug, two crows. Nobody has told them that one
/// does not need an umbrella for this kind of weather.
/// </summary>
/// <param name="spot">On the ground, with open snow all around.</param>
/// <param name="counterSide">On the ground; where the one with the mug comes from, outside the picture.</param>
sealed class CrowsUnderUmbrella(Occasion occasion, Vector3 spot, Vector3 counterSide) : Guest(occasion)
{
    const float CrowScale = 0.5f;           // as at home, see Scenes/RainyRooftops.cs
    const float WalkSpeed = 1.15f;          // meters per second; it must not spill anything
    const float InSnow = 0.30f;             // meters of the handle that nobody sees any more
    const float DeepestSnow = 0.13f;        // meters on top of the umbrella, at the end of the evening
    const float SnowSeconds = 40;           // until it is that deep

    static readonly Vector3 Powder = Hex(0xEDF1FC);

    readonly Umbrella _umbrella = new() { Shiver = 0.05f };
    readonly SnowSpray _snow = new(count: 60, Powder, glow: 0.1f, gravity: 4);
    readonly MeshBuilder _mugShape = Mug.Build(Hex(0x2E7D4F));
    readonly Vector3 _dryLeft = occasion.Stage.OnGround(spot.X - 0.27f, spot.Z + 0.50f);
    readonly Vector3 _dryRight = occasion.Stage.OnGround(spot.X + 0.21f, spot.Z + 0.50f);
    UmbrellaInWind? _wind;
    SoloWalker? _traveler;
    SoloWalker? _waiter;
    Mesh? _mug;
    Vector3? _mugSpot;                      // on the ground; until then it hangs from a bill
    float _standingFor;                     // seconds
    bool _isStanding;
    bool _isRiding = true;

    Vector3 Stuck => spot - new Vector3(0, InSnow, 0);

    /// <summary>That of whoever moves, so that it gets every frame; see <see cref="Turn"/>.</summary>
    public override Vector3 Position =>
        !_isStanding ? _umbrella.Middle
        : _waiter is { IsHere: true, IsThere: false } waiter ? waiter.Position
        : _traveler?.Position ?? spot;

    /// <summary>From the upper right, over the tree sellers.</summary>
    Vector3[] Way =>
    [
        new(17, 19, -4), new(15.5f, 14.5f, 1), new(11, 11, 5), new(8.2f, 7, 7), new(8.8f, 3.6f, 6.6f),
        Stuck + new Vector3(0, 1.0f, 0),
    ];

    /// <summary>
    /// The first crow takes its number from the common die, just as whoever stood here before did, so that nothing
    /// changes for the guests that come after it. The second one brings its own.
    /// </summary>
    public override void Start(Stage stage, Random rng)
    {
        _traveler = new SoloWalker(stage, Crows.HoodedCrow, new Random(rng.Next()), CrowScale, WalkSpeed);
        _waiter = new SoloWalker(stage, Crows.CarrionCrow, new Random(8), CrowScale, WalkSpeed);
        _wind = new UmbrellaInWind(_umbrella) { RestingLean = new(-0.10f, -0.14f) };
        _umbrella.Foot = Way[0];
    }

    protected override IEnumerator<Beat> Play()
    {
        if (_wind is not { } wind || _traveler is not { } traveler || _waiter is not { } waiter) yield break;
        yield return Wait(1.5f);
        yield return wind.Sail(Way, seconds: 8, swing: 0.36f, isLanding: true);
        yield return wind.Drop(Stuck.Y);
        _isStanding = true;
        wind.Nudge(new(-1.1f, 0.4f));
        ThrowSnow();
        waiter.AppearAt(counterSide, yaw: -MathF.PI / 2);
        waiter.Goal = Occasion.Stage.OnGround(spot.X + 1.7f, spot.Z + 2.2f);
        yield return Wait(1.6f);

        // This is the stop. All change.
        _isRiding = false;
        traveler.HopDown(Occasion.Stage.OnGround(spot.X - 1.5f, spot.Z + 1.3f), yaw: 0.9f);
        wind.Nudge(new(0.4f, -0.3f));
        yield return _ => traveler.IsSitting;
        yield return Wait(0.5f);
        traveler.Goal = _dryLeft;
        traveler.YawThere = 0.45f;

        yield return _ => waiter.IsThere;
        waiter.Goal = _dryRight;
        waiter.YawThere = -0.70f;
        yield return _ => waiter.IsThere;
        yield return Wait(0.7f);
        PutDownMug(waiter);
        waiter.Peck();
        yield return Wait(1.2f);

        // Yours. No, yours.
        while (true)
        {
            foreach (var crow in new[] { traveler, waiter })
            {
                OwnBusiness = _mugSpot;
                yield return Wait(1.4f);
                crow.Peck();
                yield return Wait(1.8f);
                OwnBusiness = Occasion.Viewer;
                yield return Wait(2.6f);
            }
        }
    }

    void ThrowSnow()
    {
        for (int i = 0; i < 26; i++)
        {
            var away = Mathematics.OnCircle(i * 2.4f, 0.5f + 0.05f * (i % 9), 1.0f + 0.17f * (i % 7));
            _snow.Throw(spot + new Vector3(0, 0.05f, 0), away, size: 0.03f + 0.004f * (i % 5), life: 0.8f);
        }
    }

    /// <summary>Between the two of them, a little in front.</summary>
    void PutDownMug(SoloWalker waiter)
    {
        var place = waiter.BillTip;
        _mugSpot = Occasion.Stage.OnGround(place.X, place.Z);
    }

    protected override void Live(float dt)
    {
        if (_isStanding)
        {
            _wind?.Stand(dt);
            _standingFor += dt;
            _umbrella.SnowDepth = DeepestSnow * Mathematics.SmoothStep(3, SnowSeconds, _standingFor);
        }
        _umbrella.Update(dt);
        _snow.Update(dt);
        if (_traveler is { } traveler)
        {
            if (_isRiding) traveler.RideOn(_umbrella.Top, yaw: 0.2f);
            Move(traveler, dt);
        }
        if (_waiter is { IsHere: true } waiter) Move(waiter, dt);
    }

    void Move(SoloWalker crow, float dt)
    {
        bool isWalking = !_isRiding && !crow.IsThere;
        if (isWalking) crow.LookAhead();
        else if (crow.IsSitting && Focus is { } point) crow.LookAt(point);
        crow.Update(dt);
    }

    public override void Draw(Renderer renderer)
    {
        _umbrella.Draw(renderer);
        _snow.Draw(renderer);
        _traveler?.Draw(renderer);
        if (_waiter is not { IsHere: true } waiter) return;
        waiter.Draw(renderer);
        // By the handle, or it would be too hot.
        var place = _mugSpot is { } onSnow
            ? Matrix4x4.CreateRotationY(-0.7f) * Matrix4x4.CreateTranslation(onSnow)
            : Matrix4x4.CreateTranslation(-0.14f, -Mug.Height * 0.8f, 0) * Matrix4x4.CreateTranslation(waiter.BillTip);
        renderer.Draw(_mug ??= _mugShape.Upload(), place, SurfaceKind.Glossy);
    }

    public override void Dispose()
    {
        _umbrella.Dispose();
        _snow.Dispose();
        if (_mug is { } mug) Raylib.UnloadMesh(mug);
        _mug = null;
    }
}
