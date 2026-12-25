using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Cameos.Penguins.Acts;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Penguins;

/// <summary>
/// A penguin who wants to fly. It has goggles, a scarf and a ramp, and it has watched the others for long enough. What
/// it does not have is a chance. But a penguin that comes out of the water at full speed is in the air for a second
/// and more, and nobody has ever said how long it has to be. Needs a scene with a <see cref="Colony"/>.
/// </summary>
public sealed class FirstFlight(SnowRamp ramp) : Cameo
{
    const float QuarterTurn = MathF.PI / 2;
    const float FlightLine = 17.2f;         // the Z of the great flight: just in front of the others
    const float FlightMiddle = 1.4f;        // the X of its highest point
    const float FlightHalf = 3.3f;          // meters from there to where it goes back into the water
    const float FlightSeconds = 3.3f;
    const float LongestWait = 11;           // seconds under water; the record is six minutes, but we have a schedule

    static readonly Vector2 BesideRamp = new(-8.0f, 18.7f);

    readonly List<Screenplay> _scripts = [];
    Stage? _stage;
    Colony? _colony;
    Flock? _flock;
    Splashes? _water;
    Leaps? _leaps;
    bool _isNoticed;

    // What the others wait for.
    bool _isOnItsWay;
    bool _hasSunk;
    bool _isFlying;
    bool _isBack;
    bool _isNext;

    Penguin Pilot => Colony.Pilot;
    Splashes Water => _water ?? throw new InvalidOperationException("Start comes first.");
    Leaps Leaps => _leaps ?? throw new InvalidOperationException("Start comes first.");
    Colony Colony => _colony ?? throw new InvalidOperationException("Enter comes first.");
    Flock Flock => _flock ?? throw new InvalidOperationException("Enter comes first.");
    Vector3 Viewer => _stage?.View.Eye ?? default;

    public override bool Done => _scripts.Count > 0 && _scripts.All(script => script.IsOver);
    public override Vector3 Position => Pilot.Middle;
    public override bool IsNoticed => _isNoticed;

    public override void Start(Stage stage, Random rng)
    {
        _stage = stage;
        _water = new Splashes(new Random(rng.Next()));
        _leaps = new Leaps(stage, ramp, _water);
    }

    public override void Enter(Flock flock)
    {
        _flock = flock;
        _colony = _stage?.Inhabitants.OfType<Colony>().FirstOrDefault()
            ?? throw new InvalidOperationException("This flight needs a scene with a colony of penguins.");
        _colony.IsDirected = true;
        _scripts.Add(new Screenplay(PlayPilot()));
        for (int i = 0; i < _colony.Others.Count; i++)
            _scripts.Add(new Screenplay(PlayAudience(_colony.Others[i], place: i)));
    }

    // ---- The pilot ----------------------------------------------------------------------------------------

    IEnumerator<Beat> PlayPilot()
    {
        var pilot = Pilot;

        // Up there. That is where one ought to be.
        Rest(pilot);
        yield return Watch(pilot, MiddleOfFlock, seconds: 2.2f);
        yield return Watch(pilot, () => Viewer, seconds: 1.2f);
        pilot.GogglesGoal = 1;
        yield return Watch(pilot, () => Viewer, seconds: 0.8f);
        pilot.LookAhead();
        _isOnItsWay = true;
        yield return Walk(pilot, BesideRamp);
        yield return Walk(pilot, new(ramp.Foot.X, ramp.Foot.Z));
        pilot.YawGoal = QuarterTurn * ramp.Heading;

        // Check the wind. There is none. Check the flippers.
        yield return Beats.Wait(0.7f);
        pilot.RaiseGoal = 1.5f;
        yield return Beats.Wait(0.6f);
        yield return Flap(pilot, seconds: 0.9f, rate: 3, width: 0.45f);
        _isNoticed = true;
        yield return Beats.Slide(0.45f, 0, 0.35f, squash => pilot.Squash = squash);
        yield return Beats.Wait(0.35f);
        yield return Leaps.RunUp(pilot, seconds: 2.0f);

        // For a moment it works. The moment is over.
        yield return Hang(pilot);
        yield return DropLikeAStone(pilot);
        Flock.Scare(pilot.Feet);
        _hasSunk = true;
        yield return Bubbles(new(pilot.Feet.X, pilot.Feet.Z), seconds: 1.6f);
        yield return WaitForFlock();

        _isFlying = true;
        yield return Fly(pilot);
        _isFlying = false;
        yield return Beats.Wait(1.1f);
        yield return Leaps.LeapAshore(pilot, new(-1.3f, 19.6f), new(-3.7f, 20.8f));
        _isBack = true;

        // It is now one of them. No comment.
        pilot.YawGoal = 0.2f;
        yield return Watch(pilot, () => Viewer, seconds: 1.0f);
        pilot.GogglesGoal = 0;
        yield return Watch(pilot, () => Viewer, seconds: 1.3f);
        yield return Bow(pilot, seconds: 1.5f);
        yield return Beats.Wait(0.8f);

        // Next, please.
        yield return Walk(pilot, new(-6.0f, 20.0f));
        pilot.YawGoal = -0.9f;
        yield return Beats.Wait(0.8f);
        _isNext = true;
        yield return Flap(pilot, seconds: 0.8f, rate: 2.5f, width: 0.5f);
        Rest(pilot);
        yield return Follow(pilot, () => Colony.Others[^1].Middle,
            until: () => _scripts.Skip(1).All(script => script.IsOver));
        Colony.IsDirected = false;
    }

    // ---- The others ---------------------------------------------------------------------------------------

    IEnumerator<Beat> PlayAudience(Penguin penguin, int place)
    {
        float late = 0.12f + 0.17f * place;             // nobody is ever quite the first to understand
        var home = Colony.HomeOf(penguin);
        Rest(penguin);
        yield return Until(() => _isOnItsWay);
        yield return Beats.Wait(late);
        yield return Follow(penguin, () => Pilot.Middle, until: () => _hasSunk);

        // They look at the water. The water looks back.
        yield return Beats.Wait(0.5f + late);
        penguin.LookAhead();
        yield return WalkFor(penguin, new(-6.1f + 0.75f * place, 19.3f + 0.25f * (place % 2)), seconds: 3.2f);
        penguin.YawGoal = 1.9f;
        yield return Follow(penguin, () => new Vector3(0, 0, FlightLine), until: () => _isFlying);
        yield return Beats.Wait(late * 0.5f);
        yield return Follow(penguin, () => Pilot.Middle, until: () => _isBack);

        yield return Applaud(penguin, seconds: 3.6f, delay: late);
        Rest(penguin);

        // So that is how it is done.
        yield return Beats.Wait(0.5f + 2 * late);
        yield return Walk(penguin, BesideRamp);
        yield return Walk(penguin, new(ramp.Foot.X - 0.6f * place, ramp.Foot.Z));
        penguin.YawGoal = QuarterTurn * ramp.Heading;
        yield return Until(() => _isNext);
        yield return Beats.Wait(1.25f * place);
        yield return Walk(penguin, new(ramp.Foot.X, ramp.Foot.Z), WalkSpeed * 1.4f);
        penguin.YawGoal = QuarterTurn * ramp.Heading;
        penguin.RaiseGoal = 1.5f;
        yield return Leaps.RunUp(penguin, seconds: 1.7f);
        yield return Leaps.JumpOff(penguin);
        yield return Beats.Wait(0.8f);

        // Several times, in fact.
        var start = new Vector2(0.2f, 16.6f);
        yield return Leaps.Leap(penguin, start, start + new Vector2(2.6f, -0.4f), height: 1.1f, seconds: 0.95f);
        yield return Beats.Wait(0.5f);
        yield return Leaps.Leap(penguin, start + new Vector2(3.8f, 0.4f), start + new Vector2(1.2f, 1.1f),
            height: 1.2f, seconds: 1.0f);
        yield return Beats.Wait(0.9f);
        yield return Leaps.LeapAshore(penguin, new(-1.3f, 18.4f + 0.35f * place),
            Vector2.Lerp(new(-4.0f, 20.0f), home, 0.6f));
        Rest(penguin);
        yield return Flap(penguin, seconds: 1.0f, rate: 5, width: 0.4f);
        Rest(penguin);
    }

    Beat Applaud(Penguin penguin, float seconds, float delay)
    {
        float elapsed = -delay;
        return dt =>
        {
            elapsed += dt;
            if (elapsed < 0) return false;
            penguin.LookAt(Pilot.Middle);
            penguin.RaiseGoal = 1.15f;
            penguin.FlapRate = 5.5f;
            penguin.FlapWidth = 0.6f;
            // Both feet off the ground at once: for a penguin that is a standing ovation.
            float hop = MathF.Abs(MathF.Sin(elapsed * 6.5f)) * SmoothStep(seconds, seconds - 0.5f, elapsed);
            penguin.Feet = OnGround(penguin.Feet) + new Vector3(0, 0.12f * hop, 0);
            return elapsed >= seconds;
        };
    }

    Vector3 OnGround(Vector3 place) => _stage?.OnGround(place.X, place.Z) ?? place;

    Vector3 MiddleOfFlock() =>
        Flock.Birds.Aggregate(Vector3.Zero, (sum, bird) => sum + bird.Position) / Flock.Birds.Count;

    // ---- The ramp -----------------------------------------------------------------------------------------

    /// <summary>
    /// Up and out, and there it stays, longer than the laws of nature allow. As long as nobody looks down, nothing can
    /// happen. Then it looks at us, and then down.
    /// </summary>
    Beat Hang(Penguin pilot)
    {
        const float riseSeconds = 0.42f;
        const float seconds = 1.75f;
        float elapsed = 0;
        var from = pilot.Feet;
        var top = ramp.Lip + new Vector3(ramp.Heading * 1.4f, 0.65f, 0);
        return dt =>
        {
            elapsed += dt;
            float share = MathF.Min(elapsed / riseSeconds, 1);
            float eased = 1 - (1 - share) * (1 - share);        // like a ball at the top of its throw
            float tremble = share < 1 ? 0 : 0.03f * MathF.Sin(elapsed * 40);
            pilot.Feet = Vector3.Lerp(from, top, eased) + new Vector3(0, tremble, 0);
            pilot.Lean *= MathF.Exp(-5 * dt);
            pilot.FlapRate = 8;
            pilot.FlapWidth = elapsed < 1.35f ? 0.65f : 0;
            pilot.Wind *= MathF.Exp(-2 * dt);
            pilot.FeetBack = 0.35f;
            if (elapsed > 0.75f) pilot.LookAt(Viewer);
            if (elapsed > 1.35f)
            {
                pilot.HeadYawGoal = 0;
                pilot.HeadPitchGoal = 0.6f;
            }
            return elapsed >= seconds;
        };
    }

    /// <summary>Without a word, and as straight as a lift.</summary>
    Beat DropLikeAStone(Penguin pilot)
    {
        float speed = 0;
        return dt =>
        {
            speed += Leaps.Gravity * dt;
            pilot.Feet -= new Vector3(0, speed * dt, 0);
            pilot.RaiseGoal = 2.7f;                             // the flippers would have liked to stay up there
            pilot.IsFalling = true;
            pilot.Wind = 0.6f;
            if (pilot.Feet.Y > 0) return false;
            Water.Splash(pilot.Feet, strength: 1);
            Leaps.Submerge(pilot);
            return true;
        };
    }

    // ---- In the water, and out of it ----------------------------------------------------------------------

    /// <summary>All that is left of the project.</summary>
    Beat Bubbles(Vector2 place, float seconds)
    {
        float untilNext = 0.7f;
        return dt =>
        {
            untilNext -= dt;
            if (untilNext <= 0)
            {
                untilNext = 0.35f;
                Water.Bubble(place);
            }
            return (seconds -= dt) <= 0;
        };
    }

    /// <summary>
    /// The splash has sent the petrels up, and they are on their way across. The pilot needs a good second from the
    /// surface to the top, so it has to start that much before they are above it.
    /// </summary>
    Beat WaitForFlock()
    {
        float waited = 0;
        return dt =>
        {
            waited += dt;
            var flying = Flock.Birds.Where(bird => bird.Mode == BirdMode.Fly).ToList();
            if (flying.Count < Flock.Birds.Count / 2) return waited > LongestWait;
            float middle = flying.Average(bird => bird.Position.X);
            float speed = flying.Average(bird => bird.Velocity.X);
            float whenAtTheTop = middle + speed * FlightSeconds * 0.42f;
            return (whenAtTheTop - FlightMiddle) * Heading >= -1.5f || waited > LongestWait;
        };
    }

    /// <summary>The way the flock is flying: 1 is to the right.</summary>
    int Heading => Flock.Side == 0 ? 1 : -1;

    /// <summary>
    /// Out of the water like a cork, up among the others, and down again. Halfway the time runs slower. That is not
    /// how it is, but it is how it feels.
    /// </summary>
    Beat Fly(Penguin pilot)
    {
        int heading = Heading;
        float top = Math.Clamp(Flock.Birds.Average(bird => bird.Position.Y) - 0.4f, 7.0f, 7.8f);
        var from = new Vector3(FlightMiddle - heading * FlightHalf, -0.6f, FlightLine);
        var to = new Vector3(FlightMiddle + heading * FlightHalf, -0.6f, FlightLine + 0.6f);
        float elapsed = 0;
        pilot.Yaw = pilot.YawGoal = QuarterTurn * heading;
        pilot.FeetBack = 1;
        pilot.RaiseGoal = 1.5f;
        Water.Splash(from, strength: 0.9f);
        return dt =>
        {
            elapsed += dt;
            float time = MathF.Min(elapsed / FlightSeconds, 1);
            // Runs through 0, a half and 1 at the same moments as the time does, but slowly around the half.
            float share = time + 0.105f * MathF.Sin(time * MathF.Tau);
            Leaps.FlyAlong(pilot, from, to, top, share);
            pilot.Wind = 0.9f;
            // In a turn like this one we see its shirt, and both flippers.
            pilot.Roll = -heading * (0.75f + 0.15f * MathF.Sin(elapsed * 4)) * SmoothStep(0.05f, 0.3f, time);
            bool isGliding = time is > 0.22f and < 0.80f;
            pilot.RaiseGoal = isGliding ? 1.55f : 0.35f;
            pilot.FlapRate = 1.6f;
            pilot.FlapWidth = isGliding ? 0.22f : 0;
            pilot.HeadYawGoal = -0.8f * pilot.Roll;             // the head stays level in the turn
            if (time < 0.30f) Water.Drip(pilot.Feet);
            if (time < 1) return false;
            Water.Splash(to, strength: 0.5f);
            Leaps.Submerge(pilot);
            return true;
        };
    }

    // ---- All the time -------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        foreach (var script in _scripts)
            script.Play(dt);
        Water.Update(dt);
    }

    public override void Draw(Renderer renderer)
    {
        Water.Draw(renderer);
    }

    public override void Dispose()
    {
        _water?.Dispose();
    }
}
