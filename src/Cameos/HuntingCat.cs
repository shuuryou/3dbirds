using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos;

/// <summary>
/// The cat stalks a bird, misses and grooms itself. Place Stage.Track in front of the ground perches so
/// perspective compensates for the oversized songbirds.
/// </summary>
public sealed class HuntingCat : AnimalCameo
{
    const float FarmCat = 0.58f;            // meters per cat unit: 34 cm at the shoulder, a big one
    const float WalkSpeed = 1.15f;          // meters per second
    const float StalkSpeed = 0.30f;
    const float LeapLength = 1.9f;          // meters
    const float LeapHeight = 0.62f;
    const float LeapSeconds = 0.62f;
    const float HeadStart = 0.35f;          // seconds between the birds leaving and the cat leaping
    const float TooShort = 1.6f;            // meters; how far it misses by, even if the bird had waited
    const float InFrontOfBirds = 4;         // meters, toward the viewer
    const float FirstStalk = 1.0f;          // how far it gets before a bird looks up
    const float SecondStalk = 0.8f;

    readonly Cat _cat;
    Flock? _flock;
    Vector3 _exit;
    Vector3 _prey;                          // where the bird sits. Sat.
    Vector3 _aim;                           // the grass in front of it
    bool _isFrozen;
    bool _isNoticed;

    /// <param name="size">1 is a big farm cat.</param>
    public HuntingCat(float size = 1) : this(new Cat(), size) { }

    HuntingCat(Cat cat, float size) : base(cat, FarmCat * size) => _cat = cat;

    public override bool IsNoticed => _isNoticed;

    /// <summary>Washing moves the head by itself.</summary>
    protected override bool IsHeadBusy => _cat.BusyShare > 0.5f && LookAt == null;

    /// <summary>
    /// Only now is it known on which side the birds are. The cat comes in from the other side and makes for the
    /// foremost bird on the ground.
    /// </summary>
    public override void Enter(Flock flock)
    {
        if (Stage is not { Track: var (left, right) } stage)
            throw new InvalidOperationException("The cat needs a scene with a Track.");
        _flock = flock;
        var (start, exit) = flock.Side == 0 ? (right, left) : (left, right);
        _prey = FindPrey(stage, flock, start, fallback: Vector3.Lerp(start, exit, 0.65f));
        _aim = _prey with { Z = MathF.Min(_prey.Z + InFrontOfBirds, start.Z) };
        Spot = start;
        _exit = exit;
        FaceAlong(_aim - Spot);
    }

    /// <summary>The nearest bird that is within reach of the path: the cat goes past nobody unnoticed.</summary>
    static Vector3 FindPrey(Stage stage, Flock flock, Vector3 start, Vector3 fallback)
    {
        const float reach = 7;              // meters behind the path
        bool IsOnGround(Vector3 spot) => MathF.Abs(spot.Y - stage.Ground(spot.X, spot.Z)) < 0.05f;
        var within = flock.Birds
            .Where(bird => IsOnGround(bird.Perch.Position))
            .Where(bird => start.Z - bird.Perch.Position.Z is > 0 and < reach)
            .Select(bird => bird.Perch.Position)
            .OrderBy(spot => Vector3.Distance(spot, start))
            .ToList();
        return within.Count > 0 ? within[0] : fallback;
    }

    // ---- The script ---------------------------------------------------------------------------------------

    protected override IEnumerator<Beat> Play()
    {
        var landing = _aim - Direction * TooShort;
        var launch = landing - Direction * LeapLength;

        // A cat out for a stroll. Then: birds.
        yield return Go(launch - Direction * (FirstStalk + SecondStalk), WalkSpeed, CatPose.Walk);
        LookAt = _prey;
        yield return Stay(0.9f, CatPose.Alert);
        yield return Stay(0.7f, CatPose.Stalk with { StepLength = 0 });
        yield return Go(launch - Direction * SecondStalk, StalkSpeed, CatPose.Stalk, untilPawIsUp: true);

        // Somebody looks up. There is no cat here, only a rather orange patch of grass.
        _isNoticed = true;
        _isFrozen = true;
        yield return Stay(2.6f, CatPose.Stalk);
        _isNoticed = false;
        yield return Stay(0.8f, CatPose.Stalk);
        _isFrozen = false;

        yield return Go(launch, StalkSpeed, CatPose.Stalk);
        yield return Wiggle(1.7f);
        // That wiggle. Everybody saw that wiggle.
        yield return GiveItselfAway(HeadStart);
        yield return Leap(launch, landing);

        // Got it! ...Has it got it?
        LookAt = null;
        yield return Stay(0.9f, CatPose.Pounce, rate: 18);
        yield return LookUnderPaw(1.5f);
        yield return WatchThemGo(1.6f);

        // It meant to do that. It came here to wash.
        YawGoal = MathF.Sign(Direction.X) * 0.70f;
        LookAt = null;
        yield return Stay(1.1f, CatPose.Sit, rate: 5);
        yield return Wash(5);
        LookAt = Viewer;
        yield return Stay(2.3f, CatPose.Sit);           // the paw stays where it is. Yes? Can it help you?
        LookAt = null;
        yield return Wash(3.6f);
        yield return PutPawDown(0.6f);
        Direction = Vector3.Normalize((_exit - Spot) with { Y = 0 });
        yield return Go(_exit, WalkSpeed * 0.8f, CatPose.Stroll);
    }

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    /// <summary>The hindquarters look for the best grip. Every cat does this, and no bird has ever noticed.</summary>
    Beat Wiggle(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            TakePose(CatPose.Coiled);
            elapsed += dt;
            float begin = Mathematics.SmoothStep(0.25f, 0.8f, elapsed);
            float end = Mathematics.SmoothStep(seconds, seconds - 0.2f, elapsed);
            _cat.HipShift = 0.045f * begin * end * MathF.Sin(elapsed * 19);
            return elapsed >= seconds;
        };
    }

    /// <summary>The birds are gone before the cat has left the ground. It is too late to call off the leap.</summary>
    Beat GiveItselfAway(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            TakePose(CatPose.Coiled);
            if (elapsed == 0)
            {
                _isNoticed = true;
                _flock?.Scare(Spot);
            }
            elapsed += dt;
            return elapsed >= seconds;
        };
    }

    Beat Leap(Vector3 from, Vector3 to)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float progress = MathF.Min(elapsed / LeapSeconds, 1);
            // Stretched out at first; the front paws reach down before they land.
            TakePose(progress < 0.7f ? CatPose.Leap : CatPose.Pounce, rate: 13);
            Spot = Vector3.Lerp(from, to, progress);
            Height = LeapHeight * 4 * progress * (1 - progress);           // a parabola, like anything thrown
            Tilt = 0.75f * (2 * progress - 1) * MathF.Min(1, 5 * (1 - progress));
            return progress >= 1;
        };
    }

    /// <summary>Lifts one paw, very carefully, in case the bird is still there.</summary>
    Beat LookUnderPaw(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            TakePose(CatPose.Pounce with { HeadPitch = 1.05f, HeadUp = 0.09f });
            _cat.BusySide = NearSide;
            var paws = new Vector3(NearSide * 0.06f, 0, CatPose.Pounce.Length / 2 + CatPose.Pounce.FrontPawForward);
            _cat.BusyPaw = paws + new Vector3(NearSide * 0.05f, 0.13f, 0.02f);
            elapsed += dt;
            float share = Mathematics.SmoothStep(0, 0.4f, elapsed)
                * Mathematics.SmoothStep(seconds, seconds - 0.3f, elapsed);
            _cat.BusyShare = share;
            return elapsed >= seconds;
        };
    }

    Beat WatchThemGo(float seconds) => dt =>
    {
        TakePose(CatPose.Alert with { HeadUp = 0.23f });
        if (_flock is { } flock)
            LookAt = flock.Birds.Aggregate(Vector3.Zero, (sum, bird) => sum + bird.Position) / flock.Birds.Count;
        return (seconds -= dt) <= 0;
    };

    /// <summary>A few licks, then once over the ear, and again.</summary>
    Beat Wash(float seconds)
    {
        const float roundSeconds = 2.4f;
        float elapsed = 0;
        return dt =>
        {
            TakePose(CatPose.Wash, rate: 6);
            elapsed += dt;
            float round = elapsed % roundSeconds / roundSeconds;
            float wipe = Mathematics.SmoothStep(0.5f, 0.72f, round) * Mathematics.SmoothStep(1, 0.8f, round);
            float lick = MathF.Sin(elapsed * 17) * (1 - wipe);

            _cat.BusySide = NearSide;
            var mouth = _cat.Head + new Vector3(NearSide * 0.02f, -0.115f, 0.10f);
            var ear = _cat.Head + new Vector3(NearSide * 0.10f, 0.03f, 0.055f);
            _cat.BusyPaw = Vector3.Lerp(mouth, ear, wipe) + new Vector3(0, 0.010f * lick, 0);
            _cat.BusyShare = Mathematics.EaseToward(_cat.BusyShare, 1, rate: 6, dt);
            _cat.ExtraHeadPitch = Mathematics.EaseToward(
                _cat.ExtraHeadPitch, 0.35f * wipe + 0.09f * lick, rate: 14, dt);
            return elapsed >= seconds;
        };
    }

    Beat PutPawDown(float seconds) => dt =>
    {
        TakePose(CatPose.Sit);
        _cat.BusyShare = Mathematics.EaseToward(_cat.BusyShare, 0, rate: 9, dt);
        if ((seconds -= dt) > 0) return false;
        _cat.BusyShare = 0;
        return true;
    };

    // ---- Details ------------------------------------------------------------------------------------------

    /// <summary>Slow when content, and a nervous twitch when hunting.</summary>
    protected override void Fidget(float dt)
    {
        if (_isFrozen) return;
        bool isHunting = PoseGoal.EarsBack > 0;
        _cat.TailSwing = isHunting ? 0.05f * MathF.Sin(Time * 7) : 0.10f * MathF.Sin(Time * 1.7f);
    }
}
