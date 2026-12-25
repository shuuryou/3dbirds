using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos;

/// <summary>
/// The flamingos parade, and a warthog has a dream. It joins the end of the line, does everything that they do, and
/// does it a beat late. Then comes the figure in which everybody stands on one leg. Needs a scene with
/// <see cref="Stage.ParadeGrounds"/> and birds that march.
/// </summary>
public sealed class LastInLine : AcrobaticWarthog
{
    const float TrotSpeed = 2.7f;           // meters per second
    const float ParadeSpeed = 0.5f;
    const float LegSeconds = 3.6f;          // from one turn to the next
    const float TurnSeconds = 0.55f;
    const float Late = 0.8f;                // seconds; it has to see first how it is done
    const int Dancers = 6;
    const float Gap = 0.75f;                // meters between them
    const float BehindTheLast = 1.9f;       // meters; a warthog is longer than a flamingo
    const float LongestWait = 11;           // seconds for the birds to line up

    Flock? _flock;
    Parade? _parade;
    Screenplay? _choreography;
    Vector3 _towardBirds;                  // length 1
    Vector3 _exit;
    float _sinceTurn;                       // seconds since the line last turned around
    float _turns;                           // how often it did
    float _turnsSeen;                       // and how many of them the warthog has noticed
    bool _isNoticed;
    bool _isMarching;
    bool _isInPosition;                     // the line stands on one leg

    public override bool IsNoticed => _isNoticed;

    /// <summary>The birds line up on their side of the water; the warthog comes from the other.</summary>
    public override void Enter(Flock flock)
    {
        if (Stage is not { } stage || flock.Side >= stage.ParadeGrounds.Length)
            throw new InvalidOperationException("The warthog needs a scene with ParadeGrounds.");
        var strip = stage.ParadeGrounds[flock.Side];
        _flock = flock;
        _parade = new Parade(stage, flock.Birds, strip, Dancers, rows: 1, start: 0.74f, heading: -1, Gap);
        _choreography = new Screenplay(Choreography(_parade));
        _towardBirds = Vector3.Normalize(strip.From - strip.To);
        _exit = strip.From - _towardBirds * 27.5f;
        Spot = _exit;
        FaceAlong(_towardBirds);
        Warthog.StepLift = 0.22f;
    }

    // ---- What the flamingos do ----------------------------------------------------------------------------

    IEnumerator<Beat> Choreography(Parade parade)
    {
        yield return LineUp(parade);
        yield return MarchOn(parade, LegSeconds);
        for (int i = 0; i < 2; i++)
        {
            yield return TurnAround(parade);
            yield return MarchOn(parade, LegSeconds);
        }
        parade.StandOnOneLeg(true);
        _isMarching = false;
        _isInPosition = true;
        yield return Balance(parade);
    }

    static Beat LineUp(Parade parade)
    {
        float elapsed = 0;
        return dt => parade.Assemble() || (elapsed += dt) > LongestWait;
    }

    Beat MarchOn(Parade parade, float seconds) => dt =>
    {
        _isMarching = true;
        parade.March(dt, ParadeSpeed);
        return (seconds -= dt) <= 0;
    };

    Beat TurnAround(Parade parade)
    {
        parade.TurnAround();
        _turns++;
        _sinceTurn = 0;
        float left = TurnSeconds;
        return dt =>
        {
            parade.March(dt, speed: 0);
            return (left -= dt) <= 0;
        };
    }

    /// <summary>They could do this all day. They do do this all day.</summary>
    Beat Balance(Parade parade) => dt =>
    {
        parade.March(dt, speed: 0, flags: false);
        if (!_isNoticed) return false;
        // One after the other they look round. Nobody says anything.
        foreach (var bird in parade.Birds)
            RestingBehavior.LookAt(bird, Position);
        return false;
    };

    // ---- What the warthog does ----------------------------------------------------------------------------

    protected override IEnumerator<Beat> Play()
    {
        var parade = _parade ?? throw new InvalidOperationException("Enter comes first.");
        var last = parade.EndOfLine;
        var endOfLine = last - _towardBirds * BehindTheLast;

        // Passing through on business, tail up. Then: art.
        yield return Go(endOfLine - _towardBirds * 1.4f, TrotSpeed, WarthogPose.Trot);
        LookAt = last + new Vector3(0, 1.15f, 0);
        yield return Stay(1.5f, WarthogPose.Curious);
        yield return WaitForMusic();
        yield return Stay(1.1f, WarthogPose.Curious);

        // Is anybody looking? Good.
        LookAt = Viewer;
        yield return Stay(1.0f, WarthogPose.Curious);
        LookAt = null;
        Warthog.StepLift = 0.55f;
        yield return CatchUp(parade);
        yield return KeepInStep(parade);

        // One leg. How hard can it be?
        LookAt = last + new Vector3(0, 0.35f, 0);
        yield return Stay(1.0f, WarthogPose.Attention);
        LookAt = null;
        yield return LiftFrontLeg(1.2f);
        LookAt = last + new Vector3(0, 0.9f, 0);
        yield return LiftFrontLeg(1.1f);

        // That was one leg up. They have one leg down.
        LookAt = null;
        yield return LiftFrontLeg(1.4f, WarthogPose.CountLegs);
        yield return RiseOnOneLeg(1.5f);
        _isNoticed = true;
        yield return StandOnOneLeg(2.6f);
        LookAt = Viewer;                                // are you getting this?
        yield return StandOnOneLeg(2.1f);
        yield return Topple(1.25f);
        Splash();
        _flock?.Scare(Spot);
        _choreography = null;

        // It stays in position. A professional would.
        LookAt = null;
        yield return Lie(1.7f);
        yield return GetUp(1.0f);
        yield return WatchThemGo(1.9f);
        yield return ShakeOff(1.0f);
        LookAt = Viewer;
        yield return Stay(1.5f, WarthogPose.Sit);

        // The show goes on, to the left, to the right, and off.
        LookAt = null;
        yield return Bow(1.2f);
        yield return MarchOff(3.4f);
        LookAt = null;
        Warthog.StepLift = 0.22f;
        yield return Go(_exit, TrotSpeed, WarthogPose.Trot);
    }

    // ---- In the line --------------------------------------------------------------------------------------

    /// <summary>It would be embarrassing to begin before they do.</summary>
    Beat WaitForMusic() => _ => _isMarching;

    /// <summary>High steps, but in a hurry, until it is where the last one of a line belongs.</summary>
    Beat CatchUp(Parade parade) => dt =>
    {
        LookAside(parade);
        TakePose(WarthogPose.Parade);
        MoveOn(ParadeSpeed * 2.1f, dt);
        var last = parade.Birds.MinBy(bird => Vector3.Distance(bird.Position, Spot));
        return last == null || Vector3.Distance(last.Position with { Y = 0 }, Spot with { Y = 0 }) < BehindTheLast;
    };

    /// <summary>
    /// Does whatever the line did a moment ago. When they turn round it is still walking into them, and a second later
    /// it finds itself leading the parade.
    /// </summary>
    Beat KeepInStep(Parade parade)
    {
        float standsFor = 0;
        return dt =>
        {
            LookAside(parade);
            TakePose(WarthogPose.Parade);
            _sinceTurn += dt;
            if (_turnsSeen < _turns && _sinceTurn > Late)
            {
                _turnsSeen++;
                Direction = -Direction;
                YawGoal = Yaw + MathF.PI;
            }
            bool isTurning = _sinceTurn > Late && _sinceTurn < Late + TurnSeconds;
            standsFor = _isInPosition ? standsFor + dt : 0;
            bool isHalted = standsFor > Late * 0.7f;
            MoveOn(isTurning || isHalted ? 0 : ParadeSpeed, dt);
            return isHalted;
        };
    }

    /// <summary>Head to the left, head to the right. No: right first.</summary>
    void LookAside(Parade parade)
    {
        float yaw = Yaw + parade.FlagAgo(Late * 0.45f);
        LookAt = Spot + new Vector3(MathF.Sin(yaw) * 6, 0.95f, MathF.Cos(yaw) * 6);
    }

    public override void Update(float dt)
    {
        _choreography?.Play(dt);
        base.Update(dt);
    }

    // ---- Afterward ---------------------------------------------------------------------------------------

    Beat WatchThemGo(float seconds) => dt =>
    {
        TakePose(WarthogPose.Sit);
        if (_flock is { } flock)
            LookAt = flock.Birds.Aggregate(Vector3.Zero, (sum, bird) => sum + bird.Position) / flock.Birds.Count;
        return (seconds -= dt) <= 0;
    };

    /// <summary>One foreleg forward, chin down. The hall is empty, but one does not leave without it.</summary>
    Beat Bow(float seconds)
    {
        float elapsed = 0;
        Direction = -_towardBirds;
        YawGoal = Yaw + MathF.PI;
        Warthog.HeadRoll = 0;
        return dt =>
        {
            elapsed += dt;
            bool isDown = elapsed > seconds * 0.35f && elapsed < seconds * 0.8f;
            TakePose(isDown ? WarthogPose.Attention with { ShoulderHeight = 0.40f, HeadPitch = 0.7f, HeadUp = -0.02f }
                : WarthogPose.Attention);
            return elapsed >= seconds;
        };
    }

    Beat MarchOff(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            TakePose(WarthogPose.Parade);
            float yaw = Yaw + 1.1f * MathF.Sign(MathF.Sin(elapsed * 6.6f));
            LookAt = Spot + new Vector3(MathF.Sin(yaw) * 6, 0.95f, MathF.Cos(yaw) * 6);
            MoveOn(ParadeSpeed * 1.2f, dt);
            return elapsed >= seconds;
        };
    }
}
