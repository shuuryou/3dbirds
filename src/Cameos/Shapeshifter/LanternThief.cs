using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Cameos.Beats;

namespace Birds3D.Cameos.Shapeshifter;

/// <summary>
/// Every child in Japan knows that a tanuki can turn into anything, as long as it has a leaf on its head. How well it
/// does so is another matter. This one is a stone lantern, it has been one all morning, and it is hungry.
/// </summary>
/// <param name="home">Where it stands among the other lanterns, waiting for its turn.</param>
/// <param name="table">Where it has to stand to reach the dumplings.</param>
/// <param name="dumplings">The near end of the stick that it has its eye on.</param>
/// <param name="kettle">Something else that one might turn into.</param>
public sealed class LanternThief(Vector3 home, Vector3 table, Vector3 dumplings, Vector3 kettle)
    : Trickster(dumplings)
{
    const float SneakSpeed = 1.15f;         // meters per second
    const float CreepSpeed = 0.62f;         // with passengers
    const float TowardUs = 0.80f;          // radians; far enough round for a face to show in the window
    const float OutOfSight = 19;            // meters from the middle

    Flock? _flock;
    BirdsOnTop? _riders;
    bool _isNoticed;
    float _idleTime;

    public override bool IsNoticed => _isNoticed;
    public override bool IsAlwaysThere => !IsGone;

    public override void Start(Stage stage, Random rng)
    {
        base.Start(stage, rng);
        Spot = home;
        FaceAlong(table - home);
    }

    public override void Enter(Flock flock)
    {
        _flock = flock;
        _riders = new BirdsOnTop(flock);
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        _riders?.Carry(SeatOnCap, Time);
    }

    /// <summary>
    /// Before its turn there is nothing to see here. Only, every ten seconds or so, the end of a tail.
    /// </summary>
    public override void Idle(float dt)
    {
        if (IsGone) return;
        _idleTime += dt;
        float wave = MathF.Sin(_idleTime * MathF.Tau / 10);
        Lantern.TailOut = 0.62f * Mathematics.SmoothStep(0.55f, 0.8f, wave);
        Lantern.TailSwing = 0.16f * MathF.Sin(_idleTime * 5);
        Lantern.Reshape();
    }

    // ---- The script ---------------------------------------------------------------------------------------

    protected override IEnumerator<Beat> Play()
    {
        var firstStop = Vector3.Lerp(home, table, 0.27f);
        var secondStop = Vector3.Lerp(home, table, 0.58f);

        // Is anybody looking?
        yield return Stay(0.9f, TanukiPose.Peeping);
        LookAt = _flock?.Birds[0].Position;
        yield return Stay(1.0f, TanukiPose.Peeping);
        LookAt = Viewer;
        yield return Stay(1.1f, TanukiPose.Peeping);
        LookAt = Dumplings;
        yield return Together(Stay(0.6f, TanukiPose.Sneaking with { StepLength = 0 }), TailTo(1, 0.5f));
        yield return Go(firstStop, SneakSpeed, TanukiPose.Sneaking);

        // Everybody is. It sits down with a bump, and remembers the tail a little later.
        _isNoticed = true;
        LookAt = null;
        yield return Stay(1.1f, TanukiPose.Peeping, rate: 22);
        yield return Together(Stay(1.4f, TanukiPose.StoneCold, rate: 22), TailTo(0, 1.2f));
        yield return Stay(0.7f, TanukiPose.StoneCold);
        _isNoticed = false;
        yield return Stay(0.8f, TanukiPose.Peeping);

        LookAt = Dumplings;
        yield return Together(Stay(0.4f, TanukiPose.Sneaking with { StepLength = 0 }), TailTo(1, 0.3f));
        yield return Go(secondStop, SneakSpeed * 1.25f, TanukiPose.Sneaking, untilPawIsUp: true);

        // Again! This time there is no time to sit down.
        _isNoticed = true;
        LookAt = Viewer;
        yield return Freeze(2.0f);
        yield return TakePassengers();
        _isNoticed = false;

        // They are not heavy. And it is not far now.
        LookAt = Dumplings;
        yield return Go(table, CreepSpeed, TanukiPose.Sneaking);
        yield return Stay(0.7f, TanukiPose.Peeping);
        yield return Steal();
        yield return Eat();

        // Of all the petals in this garden, one.
        yield return Tickle(2.7f);
        yield return HoldItIn();
        yield return Sneeze();

        yield return Together(Stay(2.2f, TanukiPose.Startled), WatchThemGo(2.2f));
        yield return LeafComesDown(2.6f);
        LookAt = Viewer;
        yield return Stay(1.5f, TanukiPose.Sit);            // you have seen nothing
        LookAt = kettle;
        yield return Stay(1.3f, TanukiPose.Sit);            // wait. That is an idea
        LookAt = Viewer;
        yield return Stay(0.6f, TanukiPose.Sit);
        yield return TurnInto(Kettle, TanukiPose.KettleStand, seconds: 1.4f);
        yield return Stay(1.5f, TanukiPose.KettleStand);    // perfect

        LookAt = null;
        FaceAlong(new Vector3(1, 0, 0.10f));
        yield return Go(Spot + Direction * (OutOfSight - Spot.X), SneakSpeed * 1.15f, TanukiPose.KettleStroll);
        IsGone = true;
    }

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    Beat TailTo(float share, float seconds)
    {
        float? from = null;
        float elapsed = 0;
        return dt =>
        {
            from ??= Lantern.TailOut;
            elapsed += dt;
            Lantern.TailOut = float.Lerp(from.Value, share, Mathematics.SmoothStep(0, seconds, elapsed));
            return elapsed >= seconds;
        };
    }

    /// <summary>One paw in the air, and nowhere to put it.</summary>
    Beat Freeze(float seconds) => dt =>
    {
        TakePose(TanukiPose.Caught, rate: 20);
        YawGoal = TowardUs;
        Lantern.ShiftPaw(NearSide, isFront: true, new Vector3(0, 0.13f, 0.09f));
        return (seconds -= dt) <= 0;
    };

    /// <summary>A free seat with a view. It takes one to find it, and then they all want to sit there.</summary>
    Beat TakePassengers()
    {
        const int seats = 4;
        const float between = 0.75f;        // seconds
        float untilNext = 0;
        float paw = 1;
        return dt =>
        {
            if (_riders is not { } riders) return true;
            untilNext -= dt;
            if (riders.Count < seats && untilNext <= 0)
            {
                riders.Invite(SeatOnCap);
                untilNext = riders.Count == 1 ? between * 2.4f : between;
            }
            if (riders.Count > 0) LookAt = SeatOnCap(0) + new Vector3(0, 2, 6);         // something is on its head
            // The paw comes down so slowly that nobody could call it a movement.
            paw = MathF.Max(0, paw - dt * 0.3f);
            Lantern.ShiftPaw(NearSide, isFront: true, new Vector3(0, 0.13f, 0.09f) * paw);
            return riders.Count == seats && riders.AreAllSitting && paw <= 0;
        };
    }

    /// <summary>The window opens, so to speak, and an arm comes out.</summary>
    Beat Steal()
    {
        const float reachSeconds = 1.3f;
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float outward = Mathematics.SmoothStep(0, reachSeconds, elapsed);
            float back = Mathematics.SmoothStep(reachSeconds + 0.35f, reachSeconds * 2, elapsed);
            Lantern.ArmGoal = ToAnimal(Dumplings);
            Lantern.ArmReach = outward - 0.72f * back;
            if (elapsed > reachSeconds) HasStick = true;
            return elapsed >= reachSeconds * 2 + 0.2f;
        };
    }

    /// <summary>Two of the three. Chewing shows, in a lantern.</summary>
    Beat Eat()
    {
        const float bite = 1.5f;            // seconds for each dumpling
        float elapsed = 0;
        LookAt = Viewer;
        return dt =>
        {
            elapsed += dt;
            float phase = elapsed % bite / bite;
            TakePose(TanukiPose.Peeping with { EyesOpen = phase < 0.25f ? 1 : 0.1f });
            YawGoal = TowardUs;
            DumplingsLeft = Dango.Count - Math.Min((int)((elapsed + bite * 0.75f) / bite), Dango.Count - 1);
            float chew = phase > 0.25f ? MathF.Sin(elapsed * 15) : 0;
            Height = 0.035f * MathF.Max(chew, 0);
            Roll = 0.025f * chew;
            if (elapsed < bite * 2) return false;
            (Height, Roll) = (0, 0);
            return true;
        };
    }

    /// <summary>It comes down like all the others, swinging from side to side, and then it does not go past.</summary>
    Beat Tickle(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float progress = MathF.Min(elapsed / seconds, 1);
            var above = Nose + new Vector3(-0.5f, 2.6f, 1.3f);
            var beforeWindow = Nose + new Vector3(0, 0.25f, 0.75f);
            // A curve through three points: go along both lines at once, and from the one to the other meanwhile.
            var falling = Vector3.Lerp(above, beforeWindow, progress);
            var arriving = Vector3.Lerp(beforeWindow, Nose, progress);
            var path = Vector3.Lerp(falling, arriving, progress);
            float swing = 0.4f * MathF.Sin(elapsed * 4.5f) * (1 - progress);
            PetalOnNose = path + new Vector3(swing, 0, 0);
            LookAt = PetalOnNose;
            TakePose(TanukiPose.Peeping with { EyesOpen = 1.2f });
            return progress >= 1;
        };
    }

    /// <summary>Ah... aah... Every breath leans it further back, and the passengers with it.</summary>
    Beat HoldItIn()
    {
        const float seconds = 2.1f;
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            PetalOnNose = Nose;
            LookAt = Viewer;
            float first = Mathematics.SmoothStep(0.2f, 0.6f, elapsed) * Mathematics.SmoothStep(1.1f, 0.8f, elapsed);
            float second = Mathematics.SmoothStep(1.1f, 1.9f, elapsed);
            Tilt = -0.07f * first - 0.17f * second;
            TakePose(TanukiPose.Peeping with { EyesOpen = 1.1f - 0.8f * first - 1.0f * second }, rate: 14);
            return elapsed >= seconds;
        };
    }

    /// <summary>
    /// ...TCHOO. One needs to concentrate to be a lantern, and nobody can do that and sneeze. The flock leaves, the
    /// passengers first.
    /// </summary>
    Beat Sneeze()
    {
        float elapsed = 0;
        bool isOut = false;
        bool isChanged = false;
        return dt =>
        {
            elapsed += dt;
            Tilt = 0.30f * Mathematics.SmoothStep(0, 0.09f, elapsed) * Mathematics.SmoothStep(0.7f, 0.2f, elapsed);
            if (!isOut)
            {
                isOut = _isNoticed = true;
                PetalOnNose = null;
                _riders?.Forget();
                _flock?.Scare(Spot);
                LoosePetals?.Throw(Nose, handful: 200, spread: 0.7f, new Vector3(1.5f, 2.2f, 5.5f), scatter: 4.5f);
                Smoke.Start(Spot + new Vector3(0, 0.53f * Size, 0));
            }
            if (!isChanged && Smoke.IsClosed)
            {
                isChanged = true;
                LeafInTheAir = Spot + new Vector3(0.3f, 3.1f, 0);
                ChangeInto(RealSelf, TanukiPose.Startled);
            }
            return elapsed >= 0.8f;
        };
    }

    Beat WatchThemGo(float seconds) => dt =>
    {
        if (_flock is { } flock)
            LookAt = flock.Birds.Aggregate(Vector3.Zero, (sum, bird) => sum + bird.Position) / flock.Birds.Count;
        return (seconds -= dt) <= 0;
    };

    /// <summary>The leaf has been up there all this time. It comes down where it belongs.</summary>
    Beat LeafComesDown(float seconds)
    {
        float elapsed = 0;
        var from = Vector3.Zero;
        return dt =>
        {
            TakePose(TanukiPose.Sit);
            if (elapsed == 0) from = LeafInTheAir ?? Spot;
            elapsed += dt;
            float progress = elapsed / seconds;
            var goal = ToWorld(CrownOfHead);
            float swing = 0.55f * MathF.Sin(elapsed * 4) * (1 - progress);
            LeafInTheAir = Vector3.Lerp(from, goal, progress) + new Vector3(swing, 0, 0);
            LookAt = LeafInTheAir;
            if (progress < 1) return false;
            LeafInTheAir = null;
            return true;
        };
    }

    Beat TurnInto(TanukiShape other, AnimalPose pose, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            if (elapsed == 0) Smoke.Start(Spot + new Vector3(0, 0.41f * Size, 0));
            elapsed += dt;
            if (!ReferenceEquals(Animal, other) && Smoke.IsClosed) ChangeInto(other, pose);
            return elapsed >= seconds;
        };
    }
}
