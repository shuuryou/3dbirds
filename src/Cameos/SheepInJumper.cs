using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos;

/// <summary>
/// A shorn sheep in an Icelandic jumper; it is not hard to guess where the wool came from. There is a loose thread at
/// the hem, and a puffin that needs something soft for its burrow. No wool gets lost: every meter that disappears into
/// the hole comes off the jumper, round after round.
/// </summary>
public sealed class SheepInJumper : AnimalCameo
{
    const float Size = 1.1f;                // meters per animal unit; 85 cm at the shoulder
    const float WalkSpeed = 1.1f;           // meters per second
    const float LooseThread = 0.9f;         // meters that hang from the hem at the start
    const float Around = 1.4f;              // meters of thread in one round of the jumper
    const float ChewsPerSecond = 1.5f;
    const float ThreadInHole = 0.16f;       // meters above the ground, where the thread gets lost in the dark

    // The part of the body that the jumper covers: from just before the hind legs to halfway up the neck.
    const float Hem = 0.20f;
    const float Collar = 0.80f;

    readonly Sheep _sheep;
    readonly Jumper _jumper;
    readonly Yarn _yarn = new();
    readonly Vector2 _doorstep;
    readonly Vector3 _outOfBurrow;          // direction, length 1

    ThievingPuffin? _puffin;
    Vector3 _exit;
    Vector3 _threadEnd;                     // lying in the grass, in a bill, or somewhere in the dark
    bool _isThreadOut = true;
    bool _isThreadLoose = true;             // nobody holds the end
    float _tension;                         // 0 slack, 1 taut
    float _snapped;                         // 0 still attached, 1 all of the thread is in the burrow
    float _chewing = 1;
    bool _isPuffinTheNews;                  // whom the others look at

    /// <param name="doorstep">X and Z in front of the burrow of the puffin.</param>
    /// <param name="yaw">In which direction the burrow opens, in degrees; 0 is toward the viewer.</param>
    public SheepInJumper(Vector2 doorstep, float yaw) : this(new Sheep(), doorstep, yaw) { }

    SheepInJumper(Sheep sheep, Vector2 doorstep, float yaw) : base(sheep, Size)
    {
        _sheep = sheep;
        _jumper = new Jumper((along, angle) => sheep.OnSkin(float.Lerp(Hem, Collar, along), angle, above: 0.020f));
        _doorstep = doorstep;
        float radians = yaw * MathF.PI / 180;
        _outOfBurrow = new Vector3(MathF.Sin(radians), 0, MathF.Cos(radians));
    }

    public override Vector3 Position => _isPuffinTheNews && _puffin is { } puffin ? puffin.Position : base.Position;

    public override void Start(Stage stage, Random rng)
    {
        base.Start(stage, rng);
        _puffin = new ThievingPuffin(stage, rng);
        if (stage.Track is not var (from, to)) throw new InvalidOperationException("The sheep needs a Track.");
        Spot = _exit = from;
        FaceAlong(to - from);
        _threadEnd = OnGround(from - Direction * 1.1f);
    }

    // ---- The script ---------------------------------------------------------------------------------------

    protected override IEnumerator<Beat> Play()
    {
        if (Stage?.Track is not var (_, meadow) || _puffin is not { } puffin) yield break;
        var door = OnGround(new Vector3(_doorstep.X, 0, _doorstep.Y));
        var doorstep = OnGround(door + _outOfBurrow * 0.25f);
        // Out of sight, behind the dark end of the tunnel, and the thread leads there as well. The turf above gets
        // thinner toward the back, so from the threshold on the puffin goes down, as in any real burrow. On the level
        // its head would come out of the grass.
        var threshold = OnGround(door - _outOfBurrow * 0.20f);
        var inside = OnGround(door - _outOfBurrow * (Burrow.Depth + 0.25f)) - new Vector3(0, 0.38f, 0);
        var hole = OnGround(door - _outOfBurrow * (Burrow.Depth + 0.05f)) + new Vector3(0, ThreadInHole, 0);

        // It is a very good jumper, and there is time to look at it.
        yield return Go(meadow, WalkSpeed, SheepPose.Walk);
        YawGoal = YawOf(Direction) - 0.50f;
        LookAt = Viewer;
        yield return Stay(3.2f, SheepPose.Stand, rate: 5);

        // Somebody drops in.
        yield return PuffinLandsNearThread(puffin);
        LookAt = puffin.Position;
        yield return Stay(1.0f, SheepPose.Stand);
        puffin.LookAt(_threadEnd);
        LookAt = Viewer;
        yield return Stay(1.1f, SheepPose.Stand);
        yield return TakeThread(puffin);
        yield return PuffinWalks(puffin, SheepPose.Stand, doorstep, threshold, inside);
        puffin.Vanish();
        _threadEnd = hole;
        yield return Stay(0.7f, SheepPose.Stand);

        // The sheep chews. It has noticed nothing, and that takes about half a jumper.
        yield return Tug(rows: 1.5f, seconds: 0.45f);
        yield return Stay(0.5f, SheepPose.Stand);
        yield return Tug(rows: 2.5f, seconds: 0.6f);
        yield return Stay(0.35f, SheepPose.Stand);
        yield return Unravel(until: 0.52f, seconds: 3.6f);
        _chewing = 0;
        LookAt = Spot - Direction * 0.45f + new Vector3(0, 0.35f, 0);         // is there a draft?
        yield return Unravel(until: 1, seconds: 3.4f, SheepPose.Puzzled);
        yield return ThreadSnaps(hole, seconds: 0.35f);

        yield return Stay(0.9f, SheepPose.Puzzled);
        LookAt = Viewer;
        yield return Stay(2.6f, SheepPose.Puzzled);                         // you saw that. You might have said so

        // Nothing is wasted out here.
        puffin.PutOnJumper();
        puffin.Emerge(inside, YawOf(_outOfBurrow));
        _isPuffinTheNews = true;
        yield return PuffinWalks(puffin, SheepPose.Puzzled, threshold, doorstep + _outOfBurrow * 1.1f);
        LookAt = puffin.Position;
        puffin.LookAt(Spot);
        yield return Stay(2.2f, SheepPose.Puzzled);
        puffin.Turn(0.15f);
        puffin.LookAt(Viewer);
        yield return Stay(1.8f, SheepPose.Puzzled);
        LookAt = Viewer;
        yield return Stay(1.0f, SheepPose.Stand);
        _chewing = 1;                                                       // oh well. It grows back
        yield return Stay(1.8f, SheepPose.Stand);

        LookAt = null;
        yield return TurnAround(seconds: 2.4f);
        puffin.Walk(threshold, inside);
        yield return Beats.Together(Go(_exit, WalkSpeed, SheepPose.Walk), VanishAtHome(puffin));
    }

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    /// <summary>It comes down beside the end of the thread, and not on its feet.</summary>
    Beat PuffinLandsNearThread(ThievingPuffin puffin)
    {
        bool hasStarted = false;
        return _ =>
        {
            TakePose(SheepPose.Stand);
            if (!hasStarted)
            {
                hasStarted = true;
                // The bill must reach the thread, so it stops a bill and a neck away from it.
                var spot = OnGround(_threadEnd + new Vector3(-0.33f, 0, 0.06f));
                var touchDown = OnGround(spot + new Vector3(-0.7f, 0, -0.13f));
                puffin.FlyIn(spot + new Vector3(-10, 6, -7), spot, yaw: MathF.PI * 0.5f, seconds: 2.0f, touchDown);
            }
            return puffin.IsSitting;
        };
    }

    Beat TakeThread(ThievingPuffin puffin)
    {
        const float halfABow = 0.27f;       // seconds until the bill is at its lowest
        float elapsed = 0;
        return dt =>
        {
            if (elapsed == 0) puffin.Peck();
            elapsed += dt;
            if (elapsed > halfABow) _isThreadLoose = false;
            return elapsed > 2 * halfABow + 0.35f;
        };
    }

    /// <param name="pose">What the sheep does in the meantime.</param>
    Beat PuffinWalks(ThievingPuffin puffin, AnimalPose pose, params Vector3[] way)
    {
        bool hasStarted = false;
        return _ =>
        {
            TakePose(pose);
            if (!hasStarted) puffin.Walk(way);
            hasStarted = true;
            return !puffin.IsWalking;
        };
    }

    static Beat VanishAtHome(ThievingPuffin puffin) => _ =>
    {
        if (puffin.IsWalking) return false;
        puffin.Vanish();
        return true;
    };

    /// <summary>One pull at the other end. The sheep rocks a little, and puts it down to the wind.</summary>
    Beat Tug(float rows, float seconds)
    {
        float before = _jumper.Unraveled;
        float elapsed = -1;
        return dt =>
        {
            if (elapsed < 0) (before, elapsed) = (_jumper.Unraveled, 0);
            elapsed += dt;
            float progress = MathF.Min(elapsed / seconds, 1);
            _tension = 1;
            _jumper.Unraveled = before + rows * SmoothStep(0, 1, progress);
            Tilt = -0.045f * MathF.Sin(progress * MathF.PI);
            return progress >= 1;
        };
    }

    /// <summary>The puffin has got the hang of it. Faster and faster, but still in pulls.</summary>
    /// <param name="until">Share of all the rows that can come off.</param>
    Beat Unravel(float until, float seconds, AnimalPose? pose = null)
    {
        float from = -1;
        float elapsed = 0;
        return dt =>
        {
            if (from < 0) from = _jumper.Unraveled;
            TakePose(pose ?? SheepPose.Stand);
            elapsed += dt;
            float progress = MathF.Min(elapsed / seconds, 1);
            // The time runs in little waves, so the thread comes in jerks. It never runs backward.
            float pulls = progress * seconds * 2.2f * MathF.Tau;
            float jerky = progress - 0.9f * MathF.Sin(pulls) / (seconds * 2.2f * MathF.Tau);
            _jumper.Unraveled = float.Lerp(from, until * Jumper.LooseRows, Math.Clamp(jerky, 0, 1));
            _tension = 0.75f - 0.25f * MathF.Cos(pulls);
            Tilt = -0.012f * MathF.Cos(pulls) * SmoothStep(1, 0.9f, progress);
            if (progress < 1) return false;
            _jumper.Unraveled = until * Jumper.LooseRows;
            return true;
        };
    }

    /// <summary>The knot at the collar holds. The thread does not, and is gone down the hole like spaghetti.</summary>
    Beat ThreadSnaps(Vector3 into, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            Tilt = -0.05f * MathF.Exp(-elapsed * 9) * MathF.Cos(elapsed * 30);
            _snapped = Math.Clamp(elapsed / seconds, 0, 1);
            _threadEnd = into;
            if (_snapped < 1) return false;
            _isThreadOut = false;
            Tilt = 0;
            return true;
        };
    }

    /// <summary>On four short-stepping legs, by way of the viewer.</summary>
    Beat TurnAround(float seconds)
    {
        float from = 0;
        float elapsed = 0;
        return dt =>
        {
            if (elapsed == 0) from = YawGoal;
            TakePose(SheepPose.Shuffle);
            elapsed += dt;
            _sheep.StepPhase += dt * 1.1f;
            YawGoal = float.Lerp(from, -YawOf(Direction), SmoothStep(0, seconds, elapsed));
            if (elapsed < seconds) return false;
            Direction = -Direction;
            return true;
        };
    }

    // ---- Every frame --------------------------------------------------------------------------------------

    protected override void Fidget(float dt)
    {
        _sheep.ChewPhase += dt * ChewsPerSecond * MathF.Tau;
        _sheep.Chewing = EaseToward(_sheep.Chewing, _chewing, rate: 9, dt);
        _sheep.TailSwing = 0.10f * MathF.Max(0, MathF.Sin(Time * 0.9f)) * MathF.Sin(Time * 21);
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        _puffin?.Update(dt);
        if (_isThreadOut) PullThread(dt);
        _jumper.Reshape();
    }

    /// <summary>
    /// The end of the thread is either dragged along by the sheep, or it is where the puffin is; and what is missing in
    /// between comes off the jumper.
    /// </summary>
    void PullThread(float dt)
    {
        var (seam, angle) = _jumper.LooseEnd;
        var from = Vector3.Transform(seam, Placement);
        if (_isThreadLoose)
        {
            // Like a toy duck on a string: it only moves once the string is tight.
            var line = _threadEnd - from;
            float length = line.Length();
            if (length > LooseThread) _threadEnd = OnGround(from + line / length * LooseThread);
            _threadEnd = OnGround(_threadEnd);
        }
        else if (_puffin is { IsHere: true } puffin)
        {
            _threadEnd = AboveFloor(puffin.BillTip);
            float missing = Vector3.Distance(_threadEnd, from) * 1.03f - LooseThread;
            _jumper.Unraveled = MathF.Max(_jumper.Unraveled, missing / Around);
            _tension = EaseToward(_tension, 0.55f, rate: 3, dt);
        }

        // Along the flank, from where the knitting ends to the hindquarters, and only then through the air.
        float seamAlong = float.Lerp(Hem, Collar, _jumper.Unraveled / (Jumper.LooseRows + 1));
        Vector3 OnFlank(float along) => Vector3.Transform(_sheep.OnSkin(along, angle, above: 0.042f), Placement);
        var hip = OnFlank(MathF.Min(0.17f, seamAlong));
        var start = Vector3.Lerp(from, _threadEnd, _snapped);
        // Into the burrow it goes by way of the entrance, and not straight through the turf.
        var entrance = Entrance();
        float inside = SmoothStep(0.10f, 0.45f, Vector3.Dot(entrance - _threadEnd, _outOfBurrow));
        var toward = Vector3.Lerp(Vector3.Lerp(hip, _threadEnd, 0.67f), entrance, inside);
        Vector3[] corners =
        [
            start,
            Vector3.Lerp(hip, _threadEnd, _snapped),
            Vector3.Lerp(Vector3.Lerp(hip, toward, 0.5f), _threadEnd, _snapped),
            Vector3.Lerp(toward, _threadEnd, _snapped),
            _threadEnd,
        ];
        float slack = (1 - _tension) * (_isThreadLoose ? 0.07f : 0.32f);
        _yarn.Lay(corners, slack, (x, z) => Stage?.Ground(x, z) ?? 0);
    }

    /// <summary>The puffin goes down into its burrow, but the floor that we see is level, and the thread stays on it.
    /// </summary>
    Vector3 AboveFloor(Vector3 bill)
    {
        var door = new Vector3(_doorstep.X, bill.Y, _doorstep.Y);
        float isInside = SmoothStep(0, 0.4f, Vector3.Dot(door - bill, _outOfBurrow));
        float lowest = OnGround(bill).Y + ThreadInHole * isInside;
        return bill with { Y = MathF.Max(bill.Y, lowest) };
    }

    /// <summary>Where the thread enters the burrow: low, and on the side of the sheep.</summary>
    Vector3 Entrance()
    {
        var right = new Vector3(_outOfBurrow.Z, 0, -_outOfBurrow.X);
        var doorstep = OnGround(new Vector3(_doorstep.X, 0, _doorstep.Y));
        return doorstep + _outOfBurrow * 0.18f + right * 0.14f + new Vector3(0, 0.18f, 0);
    }

    Vector3 OnGround(Vector3 place) => place with { Y = Stage?.Ground(place.X, place.Z) ?? 0 };

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        _jumper.Draw(renderer, Placement);
        _puffin?.Draw(renderer);
        // The thread has the colors of the rows that it came from.
        if (_isThreadOut) _yarn.Draw(renderer, distance => Jumper.WoolAt(_jumper.Unraveled - distance / Around));
    }

    public override void Dispose()
    {
        base.Dispose();
        _jumper.Dispose();
        _puffin?.Dispose();
    }
}
