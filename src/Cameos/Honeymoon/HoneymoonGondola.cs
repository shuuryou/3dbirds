using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Raylib_cs;

namespace Birds3D.Cameos.Honeymoon;

/// <summary>
/// A gondola comes by. The gondolier is a gull in a striped jumper, and the couple on the love seat are pigeons. None
/// of that is a reason for anybody to look up. But they have a pizza on board.
/// <para>Needs a scene with water and a <see cref="Stage.Track"/> on it, and birds that would steal a pizza.</para>
/// </summary>
public sealed class HoneymoonGondola : Cameo
{
    const float CruisingSpeed = 2.0f;       // meters per second
    const float CrowdedSpeed = 0.52f;
    const float BedSpeed = 1.75f;           // along the bottom of the lagoon
    const float FirstGuest = 11.5f;         // meters before the middle of the picture
    const float PeekHeight = 0.42f;         // how far the hat has to rise before one can see who is under it

    static readonly Vector3 Foam = Paint.Hex(0xA9E2DB);

    /// <summary>In the space of the boat, across the little chairs in front of the couple.</summary>
    static readonly Vector3 PizzaPlace = new(0, 0.53f, 0.98f);

    readonly GullGondolier _gondolier = new();
    readonly Pizza _pizza = new();
    readonly List<PizzaThief> _thieves = [];
    Random _rng = new(1);
    Stage? _stage;
    FloatingBoat? _boat;
    Newlyweds? _couple;
    WaterRings? _rings;
    SnowSpray? _drops;
    Screenplay? _script;
    Mesh? _hull;
    Mesh? _fittings;
    Mesh? _lid;
    bool _isNoticed;
    float _pushBefore;
    float _untilRing;

    public override bool Done => _script is { IsOver: true };
    public override Vector3 Position => (_boat?.ToWorld(new Vector3(0, 0.8f, 0.6f)) ?? default) with { Y = 0.2f };
    public override bool IsNoticed => _isNoticed;

    public override void Start(Stage stage, Random rng)
    {
        if (stage.Track is not var (left, _))
            throw new InvalidOperationException("The gondola needs a scene with a Track on the water.");
        _stage = stage;
        _rng = rng;
        _boat = new FloatingBoat(left.Y, lane: left.Z);
        _couple = new Newlyweds(_boat);
        _rings = new WaterRings(26, left.Y, Foam);
        _drops = new SnowSpray(260, Foam, glow: 0.3f, gravity: 9);
    }

    /// <summary>It comes from the side where the gulls are not, and has to go past them.</summary>
    public override void Enter(Flock flock)
    {
        if (_stage?.Track is not var (left, right) || _boat is not { } boat || _couple is not { } couple) return;
        boat.Heading = flock.Side == 0 ? -1 : 1;
        boat.X = boat.Heading > 0 ? left.X : right.X;
        float exit = MathF.Abs(right.X) + 1;
        _script = new Screenplay(Play(boat, couple, flock, exit));
    }

    // ---- The script ---------------------------------------------------------------------------------------

    IEnumerator<Beat> Play(FloatingBoat boat, Newlyweds couple, Flock flock, float exit)
    {
        // A fine morning on the water.
        boat.SpeedGoal = CruisingSpeed;
        yield return Until(() => boat.X * boat.Heading > -FirstGuest);

        // Pizza.
        _isNoticed = true;
        var guests = InviteGuests(boat, flock);
        yield return Beats.Wait(0.7f);
        boat.SpeedGoal = CrowdedSpeed;
        foreach (int party in new[] { 1, 1, 2, 3 })
        {
            foreach (var guest in guests.Take(party))
            {
                guest.TakeOff();
                _thieves.Add(guest);
            }
            guests.RemoveRange(0, Math.Min(party, guests.Count));
            yield return Until(() => _thieves.All(thief => thief.IsServed));
        }

        // A hand's breadth of rim is left, and everybody sits very still. The gondolier would like us to know that he
        // has seen it, too.
        _gondolier.Pace = 0.45f;
        boat.SpeedGoal = 0.25f;
        yield return Beats.Wait(0.8f);
        LookAtViewer(boat);
        yield return Beats.Wait(1.5f);
        _gondolier.HeadYawGoal = 0;

        // One more. A small one.
        foreach (var guest in guests)
        {
            guest.TakeOff();
            _thieves.Add(guest);
            foreach (var thief in _thieves)
                thief.LookAt(boat.ToWorld(Gondola.FerroTop));
            yield return Until(() => guest.IsAboard);
        }
        yield return Beats.Wait(1.2f);

        // It goes down with dignity.
        float bed = -GullGondolier.HatHeight + 0.04f;
        boat.Founder(bed);
        yield return Until(() => boat.Freeboard < -0.03f);
        flock.Scare(boat.ToWorld(PizzaPlace));
        SplashAround(boat);
        yield return Until(() => boat.IsOnBed);
        _isNoticed = false;

        // The booking is for forty minutes.
        yield return Beats.Wait(0.6f);
        _gondolier.Pace = 0.9f;
        boat.SpeedGoal = BedSpeed;
        yield return Beats.Wait(2.6f);

        // Is anybody looking?
        boat.SpeedGoal = 0;
        _gondolier.Pace = 0;
        yield return Beats.Wait(1.0f);
        yield return Beats.Slide(0.7f, 0, PeekHeight, lift => boat.Lift = lift);
        yield return Beats.Wait(0.5f);
        LookAtViewer(boat);
        yield return Beats.Wait(1.9f);
        _gondolier.HeadYawGoal = 0;
        yield return Beats.Wait(0.5f);
        yield return Beats.Slide(0.6f, PeekHeight, 0, lift => boat.Lift = lift);
        _gondolier.Pace = 0.9f;
        boat.SpeedGoal = BedSpeed;
        yield return Until(() => couple.Position.X * boat.Heading > exit);
    }

    static Beat Until(Func<bool> condition) => _ => condition();

    /// <summary>
    /// A quarter turn from the bow, more or less, depending on where the boat is. It stops a little short of that: a
    /// gull has its eyes at the sides, and looks at one best with one of them.
    /// </summary>
    void LookAtViewer(FloatingBoat boat)
    {
        var eye = _stage?.View.Eye ?? default;
        float aside = MathF.Atan2(eye.X - boat.X, eye.Z - boat.Lane);
        _gondolier.HeadYawGoal = aside - boat.Heading * (MathF.PI / 2 - 0.35f);
    }

    /// <summary>
    /// The nearest seven with a slice each, and at the end the smallest of the flock, who gets the top of the steel
    /// comb on the bow and none of the pizza.
    /// </summary>
    static List<PizzaThief> InviteGuests(FloatingBoat boat, Flock flock)
    {
        // Places on the boat: along it (-1 is the stern, 1 the bow), and across, with our side first.
        (float Along, float Across)[] places =
            [(0.40f, 1), (0.06f, 1), (0.44f, -1), (0.62f, 0), (0.07f, -1), (0.23f, 1), (-0.42f, 1)];
        int ourSide = -boat.Heading;
        var atRest = flock.Birds.Where(bird => bird.Mode == BirdMode.Perched).ToList();
        var last = atRest.MinBy(bird => bird.Size);
        var meeting = boat.ToWorld(PizzaPlace);
        var guests = atRest
            .Where(bird => bird != last)
            .OrderBy(bird => Vector3.Distance(bird.Position, meeting))
            .Zip(places)
            .Select((pair, number) =>
            {
                var (along, across) = pair.Second;
                var seat = across == 0
                    ? Gondola.OnDeck(along, 0)
                    : Gondola.OnRim(along, across * ourSide) + new Vector3(0, 0.03f, 0);
                return new PizzaThief(pair.First, boat, seat, PizzaPlace, slice: number);
            })
            .ToList();
        if (last != null) guests.Add(new PizzaThief(last, boat, Gondola.FerroTop, PizzaPlace, slice: null));
        return guests;
    }

    // ---- Water --------------------------------------------------------------------------------------------

    void SplashAround(FloatingBoat boat)
    {
        for (int i = 0; i < 220; i++)
        {
            var drop = boat.ToWorld(Gondola.OnRim(_rng.NextSingle() * 1.7f - 0.85f, _rng.Next(2) * 2 - 1));
            var speed = Mathematics.OnCircle(_rng.NextSingle() * MathF.Tau, 1.3f * _rng.NextSingle(),
                1.4f + 2.4f * _rng.NextSingle());
            _drops?.Throw(drop with { Y = boat.WaterLevel + 0.03f }, speed, size: 0.018f + 0.022f * _rng.NextSingle(),
                life: 0.5f + 0.5f * _rng.NextSingle());
        }
        for (int i = 0; i < 5; i++)
            _rings?.Add(boat.ToWorld(new Vector3(0, 0, i * 1.6f - 3.2f)), speed: 1.3f, width: 0.22f, life: 3,
                delay: 0.1f * i);
    }

    /// <summary>One where the blade goes in, and later a small one now and then around a hat.</summary>
    void DrawRings(FloatingBoat boat, float dt)
    {
        float push = _gondolier.Push;
        if (push > 0 && _pushBefore <= 0 && _gondolier.Pace > 0)
            _rings?.Add(boat.ToWorld(_gondolier.Blade), speed: 0.6f, width: 0.09f, life: 1.6f);
        _pushBefore = push;
        _untilRing -= dt;
        if (_couple is not { IsAfloat: true } || _untilRing > 0) return;
        _untilRing = 0.55f;
        _rings?.Add(boat.ToWorld(Gondola.OnDeck(Gondola.SternDeck, 0)), speed: 0.55f, width: 0.10f, life: 1.8f);
        _rings?.Add(_couple.Position, speed: 0.55f, width: 0.10f, life: 2.2f, delay: 0.2f);
    }

    // ---- Every frame --------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        if (_boat is not { } boat) return;
        _script?.Play(dt);
        boat.Surge = 0.22f * _gondolier.Push * MathF.Min(_gondolier.Pace, 1);
        boat.Update(dt);
        _gondolier.Update(dt);
        _couple?.Update(dt);
        foreach (var thief in _thieves)
            thief.Update(dt);
        DrawRings(boat, dt);
        _rings?.Update(dt);
        _drops?.Update(dt);
    }

    public override void Draw(Renderer renderer)
    {
        if (_boat is not { } boat) return;
        var place = boat.Placement;
        renderer.Draw(_hull ??= Gondola.BuildHull().Upload(), place, SurfaceKind.Glossy);
        renderer.Draw(_fittings ??= Gondola.BuildFittings(hasSeat: false).Upload(), place);
        _gondolier.Draw(renderer, place);
        _couple?.Draw(renderer);
        DrawPizza(renderer, Matrix4x4.CreateTranslation(PizzaPlace) * place);
        // With so many guests the floor is far below the surface, as in any boat. The lid keeps it dry, for as long as
        // the rim is above the water.
        renderer.DrawLid(_lid ??= Gondola.BuildLid().Upload(), place);
        _rings?.Draw(renderer);
        _drops?.Draw(renderer);
    }

    void DrawPizza(Renderer renderer, Matrix4x4 tray)
    {
        _pizza.DrawTray(renderer, tray);
        for (int slice = 0; slice < Pizza.Slices; slice++)
        {
            var owner = _thieves.Find(thief => thief.Slice == slice);
            if (owner == null) _pizza.DrawSlice(renderer, Pizza.InTray(slice) * tray);
            else if (owner.PlaceOfSlice(tray) is var (place, size)) _pizza.DrawSlice(renderer, place, size);
        }
    }

    public override void Dispose()
    {
        if (_hull is { } hull) Raylib.UnloadMesh(hull);
        if (_fittings is { } fittings) Raylib.UnloadMesh(fittings);
        if (_lid is { } lid) Raylib.UnloadMesh(lid);
        _hull = _fittings = _lid = null;
        _gondolier.Dispose();
        _pizza.Dispose();
        _couple?.Dispose();
        _rings?.Dispose();
        _drops?.Dispose();
    }
}
