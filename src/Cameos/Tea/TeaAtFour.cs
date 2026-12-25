using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Tea;

/// <summary>
/// Every afternoon at four a tortoise carries the tea across the lawn, to a pigeon. It takes its time, and it has never
/// spilled a drop. Then a parakeet wants to help. Needs a scene with a <see cref="TeaWalk"/>, and with an
/// <see cref="IndignantPigeon"/> at the other end of it.
/// </summary>
public sealed class TeaAtFour(TeaWalk walk) : Cameo
{
    const float Pace = 0.42f;               // meters per second, with a full cup
    const float PaceHome = 0.55f;           // and when it no longer matters
    const float FrontDoor = 0.78f;          // meters along the way: here the head is out of the house

    Stage? _stage;
    TeaCarrier? _tortoise;
    SugarAccident? _accident;
    HelpfulParakeet? _helper;
    IndignantPigeon? _pigeon;
    Screenplay? _script;
    Route _way = new([Vector3.Zero, Vector3.UnitX]);
    bool _isNoticed;
    float _time;

    public override bool Done => _script is { IsOver: true };
    public override Vector3 Position => (_tortoise?.Spot ?? _way.PointAt(0)) + new Vector3(0, 0.8f, 0);
    public override bool IsNoticed => _isNoticed;

    // ---- Before it begins ---------------------------------------------------------------------------------

    public override void Start(Stage stage, Random rng)
    {
        const int stepsPerCorner = 12;
        _stage = stage;
        _pigeon = stage.Loners.OfType<IndignantPigeon>().FirstOrDefault();
        Vector3[] corners = [.. walk.Corners.Select(place => new Vector3(place.X, 0, place.Y))];
        var points = Enumerable.Range(0, (corners.Length - 1) * stepsPerCorner + 1)
            .Select(i => PointOnCurve(corners, i / (float)stepsPerCorner))
            .Select(point => stage.OnGround(point.X, point.Z));
        _way = new Route([.. points]);
        _tortoise = new TeaCarrier(stage, _way, rng);
        _accident = new SugarAccident(_tortoise.Service, rng);
    }

    public override void Enter(Flock flock)
    {
        if (_tortoise is not { } tortoise || _accident is not { } accident) return;
        _helper = new HelpfulParakeet(flock, tortoise, accident);
        _script = new Screenplay(Play(flock, tortoise, accident, _helper));
    }

    /// <summary>How far one has to walk until the hose is underfoot.</summary>
    float DistanceToHose()
    {
        float distance = 0;
        while (distance < _way.Length && _way.PointAt(distance).X < walk.HoseX)
            distance += 0.05f;
        return distance;
    }

    // ---- The script ---------------------------------------------------------------------------------------

    IEnumerator<Beat> Play(Flock flock, TeaCarrier tortoise, SugarAccident accident, HelpfulParakeet helper)
    {
        float hose = DistanceToHose();
        var viewer = _stage?.View.Eye ?? default;

        // Four o'clock. Is the way clear?
        yield return tortoise.WalkTo(FrontDoor, Pace);
        yield return tortoise.Extend(neck: 1.15f, seconds: 0.9f);
        yield return tortoise.Look(yaw: 0.8f, pitch: 0.05f, seconds: 0.9f);
        yield return tortoise.Look(yaw: -0.8f, pitch: 0.05f, seconds: 0.9f);
        yield return tortoise.Look(yaw: 0, pitch: 0, seconds: 0.4f);
        _isNoticed = true;
        yield return tortoise.WalkTo(hose - TeaCarrier.FrontFeet - 0.24f, Pace);
        yield return new HoseCrossing(tortoise).Cross(hose, Pace);

        // Nobody has ever been this proud of a full cup.
        yield return Beats.Together(tortoise.WalkTo(_way.Length, Pace), PigeonExpectsTea(tortoise, delay: 1));
        yield return tortoise.Look(yaw: 0, pitch: 0.25f, seconds: 0.8f);

        // Can I help?
        yield return helper.Come(1.6f);
        yield return helper.SitDown();
        yield return ConsiderTail(tortoise, helper, 1.7f);
        yield return helper.TakeSugar();
        yield return helper.LookRound(1.6f, viewer);
        yield return helper.DropSugar();
        yield return WatchDrop(tortoise, accident, helper);

        // It can be heard to spread.
        tortoise.NeckGoal = 1.5f;
        yield return EverybodyLooksAtBlot(tortoise, helper, 2.4f);
        yield return LookAtViewer(tortoise, viewer, 2.4f);
        yield return LookAtEachOther(tortoise, helper, 1.5f);
        Shout(flock, helper);
        tortoise.LeanGoal = 0;
        tortoise.NeckGoal = 0.55f;          // a tortoise knows what to do when somebody shouts
        yield return Beats.Together(tortoise.Look(yaw: 0, pitch: 0, seconds: 1.5f), PigeonWatchesThemGo(flock, 1.5f));

        // One cannot possibly serve that. One can only start again.
        yield return tortoise.Look(yaw: 0, pitch: -0.15f, seconds: 1.0f);
        yield return tortoise.Blink(0.8f);
        yield return tortoise.TurnAround(3.6f);
        PigeonMinds(null);
        yield return tortoise.WalkTo(FrontDoor, PaceHome);
        yield return tortoise.Extend(neck: 0.35f, seconds: 0.5f);
        yield return tortoise.WalkTo(0, PaceHome);
    }

    // ---- What everybody thinks of it ----------------------------------------------------------------------

    /// <summary>There is something green in front of its nose, and it was not there before.</summary>
    static Beat ConsiderTail(TeaCarrier tortoise, HelpfulParakeet helper, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float share = elapsed / seconds;
            tortoise.Face(yaw: share < 0.45f ? 0 : share < 0.75f ? 0.45f : -0.45f, pitch: 0.10f);
            helper.Turn(0.5f * MathF.Sin(elapsed * 4));
            return elapsed >= seconds;
        };
    }

    /// <summary>It goes up, and everybody goes up with it. Then it comes down.</summary>
    Beat WatchDrop(TeaCarrier tortoise, SugarAccident accident, HelpfulParakeet helper) => _ =>
    {
        if (accident.Drop is not { } drop) return true;
        EverybodyLooksAt(drop, tortoise, helper);
        return false;
    };

    Beat EverybodyLooksAtBlot(TeaCarrier tortoise, HelpfulParakeet helper, float seconds) => dt =>
    {
        EverybodyLooksAt(Vector3.Transform(TeaService.BlotPlace, tortoise.TrayPlace), tortoise, helper);
        return (seconds -= dt) <= 0;
    };

    void EverybodyLooksAt(Vector3 point, TeaCarrier tortoise, HelpfulParakeet helper)
    {
        tortoise.Target = point;
        helper.LookAt(point);
        PigeonMinds(point);
    }

    static Beat LookAtViewer(TeaCarrier tortoise, Vector3 viewer, float seconds)
    {
        const float lidsDown = 0.35f;       // seconds
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            tortoise.Target = viewer;
            float sinceHalf = elapsed - seconds / 2;
            if (sinceHalf is > 0 and < lidsDown) tortoise.ShutEyes();
            return elapsed >= seconds;
        };
    }

    Beat LookAtEachOther(TeaCarrier tortoise, HelpfulParakeet helper, float seconds) => dt =>
    {
        tortoise.Target = _pigeon?.Position;
        PigeonMinds(helper.Position ?? Position);
        if (_pigeon is { } pigeon) helper.LookAt(pigeon.Position);
        return (seconds -= dt) <= 0;
    };

    // ---- The pigeon ---------------------------------------------------------------------------------------

    void PigeonMinds(Vector3? point)
    {
        if (_pigeon != null) _pigeon.Stare = point;
    }

    /// <summary>There it comes. The pigeon has seen it as well, and stops walking about.</summary>
    Beat PigeonExpectsTea(TeaCarrier tortoise, float delay) => dt =>
    {
        delay -= dt;
        if (delay > 0) return false;
        PigeonMinds(tortoise.Spot + new Vector3(0, 0.97f, 0));
        return true;
    };

    /// <summary>It has been wanting to say this for fifty years. All of them leave, the helper first.</summary>
    void Shout(Flock flock, HelpfulParakeet helper)
    {
        _pigeon?.Shout();
        helper.Resign();
        _isNoticed = false;
        flock.Scare(_pigeon?.Position ?? Position);
    }

    Beat PigeonWatchesThemGo(Flock flock, float seconds) => dt =>
    {
        PigeonMinds(flock.Birds[0].Position);
        return (seconds -= dt) <= 0;
    };

    // ---- Every frame --------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        _time += dt;
        _script?.Play(dt);
        if (_tortoise is not { } tortoise) return;
        tortoise.Update(dt);
        // Every step gives the cup a tiny push. It is the only sound in the garden.
        tortoise.Service.Update(push: 5 * tortoise.WalkShare * MathF.Sin(_time * 9), dt);
        _accident?.Update(tortoise.TrayPlace, dt);
        _helper?.Update();
    }

    public override void Draw(Renderer renderer)
    {
        _tortoise?.Draw(renderer);
        _accident?.Draw(renderer);
        _helper?.Draw(renderer);
    }

    public override void Dispose()
    {
        _tortoise?.Dispose();
        _accident?.Dispose();
    }
}
