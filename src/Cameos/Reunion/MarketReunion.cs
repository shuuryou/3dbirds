using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Market;
using Birds3D.TimeOfDay;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The guests of all the other scenes have come to the Christmas market. There is no plot. Everybody does one small
/// thing, all at the same time, and one has to look around to find them. Only two things are arranged: at some point
/// everybody looks up, and the slowest of them switches on the star.
/// <para>
/// A cameo made of cameos: this class hands every call on to each <see cref="Guest"/>. It belongs to one scene, and
/// most of the numbers below are places on that square.
/// </para>
/// </summary>
/// <param name="cable">The string of bulbs that leads to the star.</param>
/// <param name="drinksStall">On the ground; where the hot drinks are sold.</param>
/// <param name="drinksYaw">Which way that stall faces, in degrees.</param>
public sealed class MarketReunion(StringOfBulbs cable, Vector3 drinksStall, float drinksYaw) : Cameo
{
    readonly List<Turn> _turns = [];
    int _frame;
    Occasion? _occasion;
    PelicanWithTree? _pelican;
    SlothOnString? _sloth;
    Screenplay? _script;
    Screenplay? _weather;
    Flock? _flock;

    /// <summary>The sloth and the odd lantern have been here all evening, and in the end everybody stays.</summary>
    public override bool IsAlwaysThere => true;

    public override bool Done => _script is { IsOver: true };

    /// <summary>The birds are used to people. They only look up when the star does something.</summary>
    public override bool IsNoticed => _occasion is { Star.IsLit: true };

    public override Vector3 Position => _occasion?.Star.Position ?? default;

    // ---- The guest list -----------------------------------------------------------------------------------

    public override void Start(Stage stage, Random rng)
    {
        var star = stage.Inhabitants.OfType<TreeStar>().Single();
        var carousel = stage.Inhabitants.OfType<Carousel>().Single();
        var occasion = _occasion = new Occasion(stage, star, carousel);
        Vector3 On(float x, float z) => stage.OnGround(x, z);

        _sloth = new SlothOnString(occasion, cable);
        _pelican = new PelicanWithTree(occasion, from: new(-23, 0, 10.6f), to: new(1.2f, 0, 10.6f));
        var stall = Matrix4x4.CreateRotationY(drinksYaw * MathF.PI / 180)
            * Matrix4x4.CreateTranslation(On(drinksStall.X, drinksStall.Z));
        Cameo[] guests =
        [
            _sloth,
            new OddLantern(occasion, spot: On(6.6f, 12.6f), better: On(9.2f, 12.6f)),

            // Left: gingerbread and snow
            new LadyAtGingerbread(occasion, from: On(-25, -2.4f), counter: On(-8.7f, -3.5f),
                heart: new(-9.05f, 1.72f, -5.5f)),
            new GhostInQueue(occasion, spot: On(-11.4f, -2.6f), ahead: new(-9.6f, 1.5f, -5)),
            new PuffinAndSnowman(occasion, snowman: On(-9.9f, 8)),
            new FoxInHeap(occasion, from: On(-19, 6.4f), hole: new(-4.4f, 0, 6.4f)),

            // The middle
            new CatOnCarousel(occasion, seat: 2),
            new PenguinOnCarousel(occasion, seat: 6),
            new WarthogOnOneLeg(occasion, from: On(25, -10.4f), corner: On(5.4f, -10.2f), stage: On(4.6f, 2.4f)),
            _pelican,

            // Right: the tree and the hot drinks
            new MooseWithLights(occasion, from: On(26, -1.6f), to: On(9.0f, -1.0f)),
            new VisitorAtStall(occasion, stall, from: On(22, 7)),
            new CrowsUnderUmbrella(occasion, spot: On(9.8f, 6.2f), counterSide: On(22, 10)),
            new TortoiseWithTea(occasion, from: On(22, 8.8f), to: On(13.6f, 8.6f)),
        ];
        foreach (var guest in guests)
        {
            guest.Start(stage, rng);
            _turns.Add(new Turn(guest, number: _turns.Count, pace: PaceOf(guest)));
        }
    }

    /// <summary>
    /// To build a body again takes between half a millisecond and a whole one (the ghost), and a frame has room for ten
    /// in all. The fox is close by and has quick legs. The sloth moves less than five centimeters in six frames.
    /// </summary>
    static int PaceOf(Cameo guest) => guest switch
    {
        SlothOnString or GhostInQueue => 6,
        FoxInHeap or VisitorAtStall => 3,
        _ => 4,
    };

    // ---- What is arranged ---------------------------------------------------------------------------------

    public override void Enter(Flock flock)
    {
        _flock = flock;
        if (_occasion == null || _pelican == null || _sloth == null)
            throw new InvalidOperationException("Start comes first.");
        foreach (var turn in _turns)
            turn.Guest.Enter(flock);
        _script = new Screenplay(Play(_occasion, _pelican, _sloth));
        if (_occasion.Stage.DayCycle is { } day) _weather = new Screenplay(DimTheDay(day, _occasion, _pelican));
    }

    /// <summary>
    /// By day a star is nothing special. So while everybody looks up, a cloud happens to pass in front of the sun, and
    /// once it is a little darker, the star turns out to be the main switch: the tree, the stalls, the strings and in
    /// the end all the windows come on behind it. After dark none of this makes a difference.
    /// </summary>
    static IEnumerator<Beat> DimTheDay(DayCycle day, Occasion occasion, PelicanWithTree pelican)
    {
        yield return _ => pelican.HasArrived;
        yield return Beats.Slide(8, 0, 1, value => day.PassingCloud = value);
        yield return _ => occasion.Star.IsLit;
        yield return Beats.Slide(4, 0, 1, value => day.MainSwitch = value);
        yield return Beats.Wait(14);
        yield return Beats.Slide(14, 1, 0, value => day.PassingCloud = value);
    }

    IEnumerator<Beat> Play(Occasion occasion, PelicanWithTree pelican, SlothOnString sloth)
    {
        // A pelican looks up. Whoever stands next to it looks up as well, as one does. In the end even the carousel
        // holds its breath.
        yield return _ => pelican.HasArrived;
        occasion.Look(occasion.Star.Position, pelican.Position);
        occasion.Carousel.PaceGoal = 0;

        yield return _ => sloth.HasTouchedStar;
        occasion.Star.SwitchOn();
        _flock?.Scare(occasion.Star.Position);
        yield return Beats.Wait(5);

        // And then, for no reason at all, they look at you.
        occasion.Look(occasion.Viewer, occasion.Star.Position);
        yield return Beats.Wait(5);
        occasion.Look(null, pelican.Position);
        occasion.Carousel.PaceGoal = 1;
    }

    // ---- Everybody ----------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        _occasion?.Update(dt);
        _script?.Play(dt);
        _weather?.Play(dt);
        _frame++;
        foreach (var turn in Present)
            turn.Update(dt, _frame);
    }

    public override void Idle(float dt) => Update(dt);

    /// <summary>Before its turn there are only two of them.</summary>
    IEnumerable<Turn> Present => _script == null ? _turns.Where(turn => turn.Guest.IsAlwaysThere) : _turns;

    public override void Draw(Renderer renderer)
    {
        foreach (var turn in Present)
            turn.Guest.Draw(renderer);
    }

    public override void DrawTransparent(Renderer renderer)
    {
        foreach (var turn in Present)
            turn.Guest.DrawTransparent(renderer);
    }

    public override void Dispose()
    {
        foreach (var turn in _turns)
            turn.Guest.Dispose();
    }
}
