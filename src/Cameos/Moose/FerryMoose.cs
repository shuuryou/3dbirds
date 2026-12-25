using System.Numerics;
using Birds3D.Cameos.Penguins;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Moose;

/// <summary>
/// The lord of the woods wades out of the mist, and it is magnificent. Then two geese take its antlers for a jetty. It
/// could make a scene. Instead it goes where nobody can see its face, and for a while there is only a pair of antlers
/// on the lake, with passengers.
/// </summary>
sealed class FerryMoose : AnimalCameo
{
    const float WadingSpeed = 1.6f;         // meters per second
    const float DivingSpeed = 1.1f;

    // How far its hooves are below the surface, in meters. The lake has a bed, but that is not where the joke is.
    const float KneeDeep = 0.38f;           // no deeper, or nobody can see how tall it is
    const float AntlerDeep = 2.09f;
    const float Gone = 3.5f;

    readonly Moose _moose;
    readonly List<AntlerPassenger> _passengers = [];
    Splashes _water = new(new Random(0));
    Random _rng = new(0);
    Flock? _flock;
    int _away = 1;                          // the side without birds: -1 left, 1 right
    float _depth = KneeDeep;
    float _dripping;                        // seconds that it will go on
    float _nextBubble;
    Vector3 _lastSpot;
    bool _isNoticed;

    public FerryMoose() : this(new Moose()) { }

    FerryMoose(Moose moose) : base(moose, Moose.Size) => _moose = moose;

    public override bool IsNoticed => _isNoticed;
    public override Vector3 Position => Spot with { Y = MathF.Max(1.9f - _depth, 0.3f) };

    float WaterLevel => Stage?.Water?.Level ?? 0;

    public override void Start(Stage stage, Random rng)
    {
        base.Start(stage, rng);
        _rng = rng;
        _water.Dispose();
        _water = new Splashes(rng);
    }

    /// <summary>
    /// From the side where the birds are not. On the right it comes from behind the trees. On the left there are a
    /// cabin and a jetty in the way, so there it rises out of the mist, antlers first.
    /// </summary>
    public override void Enter(Flock flock)
    {
        _flock = flock;
        _away = flock.Side == 0 ? 1 : -1;
        Spot = _lastSpot = _away > 0 ? new Vector3(27, 0, -28) : new Vector3(-3.5f, 0, -31);
        _depth = _away > 0 ? KneeDeep : Gone;
        _moose.LilySide = _away;            // toward us, on the way in
        FaceAlong(CenterStage - Spot);
        SetHeight();
    }

    Vector3 CenterStage => new(_away * 0.4f, 0, 8.5f);

    // ---- The script ---------------------------------------------------------------------------------------

    protected override IEnumerator<Beat> Play()
    {
        // Out of the mist, one long leg after the other.
        yield return Beats.Together(Go(CenterStage - Direction * 15, WadingSpeed, MoosePose.Wade),
            Sink(5, KneeDeep));
        _isNoticed = true;
        yield return Go(CenterStage, WadingSpeed, MoosePose.Wade);
        YawGoal = -_away * 0.45f;                           // its better side
        yield return Stay(2.4f, MoosePose.Magnificent, rate: 3);

        // Ah. A jetty.
        yield return Board(side: -_away);
        yield return Dip(side: -_away, 1.3f);
        LookAt = Viewer;
        yield return Stay(1.5f, MoosePose.Burdened);
        LookAt = null;
        yield return Board(side: _away);
        yield return Dip(side: _away, 1.0f);
        yield return LookAside(1.1f, _away * 0.75f);        // are they still there? They are still there.
        yield return LookAside(1.1f, -_away * 0.75f);
        LookAt = Viewer;
        yield return Stay(1.6f, MoosePose.Burdened);
        LookAt = null;

        // There is one place where nobody will see this.
        Direction = Vector3.Normalize(new Vector3(_away, 0, 0.30f));
        yield return Beats.Together(Go(Spot + Direction * 5.6f, DivingSpeed, MoosePose.Submarine),
            Sink(4.0f, AntlerDeep));
        yield return Stay(1.5f, MoosePose.Submarine with { StepLength = 0 });

        // One has to breathe.
        _water.Splash(Spot, strength: 0.9f);
        _dripping = 5;
        yield return Beats.Together(Sink(0.9f, KneeDeep), Stay(0.9f, MoosePose.Magnificent, rate: 9));
        YawGoal = _away * 0.35f;
        yield return Stay(1.0f, MoosePose.Burdened);
        LookAt = Viewer;
        yield return Stay(1.9f, MoosePose.Burdened);
        LookAt = null;
        yield return ShakeHead(1.1f);

        yield return WatchThemGo(2.0f);
        LookAt = Viewer;
        yield return Stay(1.2f, MoosePose.Magnificent, rate: 3);
        LookAt = null;
        yield return EatTheLily(2.6f);

        // And back to where it was so quiet.
        Direction = Vector3.Normalize(new Vector3(-_away * 0.6f, 0, -1));
        yield return Beats.Together(Go(Spot + Direction * 5.5f, DivingSpeed, MoosePose.Submarine), Sink(5.0f, Gone));
        yield return Beats.Wait(0.8f);
    }

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    /// <summary>The nearest goose that has nothing else to do comes over and sits down.</summary>
    Beat Board(int side)
    {
        AntlerPassenger? goose = null;
        return dt =>
        {
            TakePose(_passengers.Count == 0 ? MoosePose.Magnificent : MoosePose.Burdened);
            goose ??= Invite(side);
            return goose == null || goose.IsAboard;
        };
    }

    AntlerPassenger? Invite(int side)
    {
        var bird = _flock?.Birds
            .Where(bird => bird.Mode == BirdMode.Perched && !bird.IsUnderOrders)
            .MinBy(bird => Vector3.Distance(bird.Position, Spot));
        if (bird == null) return null;
        var goose = new AntlerPassenger(bird, () => Vector3.Transform(_moose.Seat(side), Placement));
        goose.SetOff();
        _passengers.Add(goose);
        return goose;
    }

    /// <summary>A goose weighs five kilos. The head goes down on that side, comes up again, and is held very still.
    /// </summary>
    Beat Dip(int side, float seconds)
    {
        float elapsed = 0;
        float before = _moose.HeadRoll;
        return dt =>
        {
            TakePose(MoosePose.Burdened, rate: 10);
            elapsed += dt;
            float swing = MathF.Exp(-3.2f * elapsed) * MathF.Cos(elapsed * 9);
            // With both seats taken it is in balance again.
            float rest = _passengers.Count == 1 ? 0.09f : 0;
            _moose.HeadRoll = -side * (rest - (rest + 0.16f * Mathematics.SmoothStep(0, 0.1f, elapsed)) * swing)
                + before * MathF.Exp(-6 * elapsed);
            return elapsed >= seconds;
        };
    }

    Beat LookAside(float seconds, float yaw) => dt =>
    {
        TakePose(MoosePose.Burdened);
        float direction = Yaw + yaw;
        LookAt = Spot + new Vector3(MathF.Sin(direction) * 8, 1.4f, MathF.Cos(direction) * 8);
        return (seconds -= dt) <= 0;
    };

    Beat Sink(float seconds, float depth)
    {
        float before = _depth;
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            _depth = float.Lerp(before, depth, Mathematics.SmoothStep(0, seconds, elapsed));
            return elapsed >= seconds;
        };
    }

    /// <summary>End of the line. All change, please.</summary>
    Beat ShakeHead(float seconds)
    {
        const float asked = 0.25f;          // seconds; politely, and then not
        float elapsed = 0;
        bool haveLeft = false;
        return dt =>
        {
            TakePose(MoosePose.Burdened);
            elapsed += dt;
            float strength = Mathematics.SmoothStep(0, 0.2f, elapsed)
                * Mathematics.SmoothStep(seconds, seconds - 0.35f, elapsed);
            _moose.HeadRoll = 0.34f * strength * MathF.Sin(elapsed * 21);
            _moose.LilySwing = 0.9f * strength * MathF.Sin(elapsed * 21 - 1);
            for (int i = 0; i < 3; i++)
                _water.Drip(Vector3.Transform(_moose.Seat(i % 2 * 2 - 1), Placement));
            if (!haveLeft && elapsed > asked)
            {
                haveLeft = true;
                _passengers.Clear();
                _flock?.Scare(Spot);
            }
            return elapsed >= seconds;
        };
    }

    Beat WatchThemGo(float seconds) => dt =>
    {
        TakePose(MoosePose.Magnificent, rate: 3);
        if (_flock is not { } flock) return true;
        // A neck with thirty kilos on it does not look over its own shoulder.
        var birds = flock.Birds.Aggregate(Vector3.Zero, (sum, bird) => sum + bird.Position) / flock.Birds.Count;
        float turn = MathF.IEEERemainder(YawOf(birds - Spot) - Yaw, MathF.Tau);
        LookAt = Spot + Vector3.Transform(new Vector3(0, 0, 20),
            Matrix4x4.CreateRotationY(Yaw + Math.Clamp(turn, -0.8f, 0.8f))) + new Vector3(0, 6, 0);
        return (seconds -= dt) <= 0;
    };

    /// <summary>So that is where breakfast was.</summary>
    Beat EatTheLily(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float chewing = 0.05f * MathF.Sin(elapsed * 10);
            TakePose(MoosePose.Burdened with { HeadPitch = 0.12f + chewing, EyesOpen = 0.45f }, rate: 9);
            _moose.LilyLeft = Mathematics.SmoothStep(0.6f, 0.2f, elapsed);
            _moose.HeadRoll = -0.16f * _away
                * Mathematics.SmoothStep(0, 0.25f, elapsed)
                * Mathematics.SmoothStep(1, 0.5f, elapsed);
            return elapsed >= seconds;
        };
    }

    // ---- Water --------------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        base.Update(dt);
        SetHeight();
        foreach (var goose in _passengers)
            goose.Update(Yaw + 0.5f * _moose.HeadYaw, dt);
        DisturbTheWater(dt);
        _water.Update(dt);
    }

    /// <summary>The body of a story walks on the ground; this one also decides how deep the ground is.</summary>
    void SetHeight()
    {
        float ground = Stage?.Ground(Spot.X, Spot.Z) ?? 0;
        Spot = Spot with { Y = ground };
        Height = WaterLevel - _depth - ground;
    }

    void DisturbTheWater(float dt)
    {
        var velocity = (Spot - _lastSpot) with { Y = 0 } / MathF.Max(dt, 1e-4f);
        _lastSpot = Spot;
        _moose.LilySwing = Mathematics.EaseToward(_moose.LilySwing, 0.12f * MathF.Sin(Time * 3.1f), rate: 5, dt);
        if (_depth < Gone - 0.6f)
        {
            // Chest and hindquarters each push their own wave.
            var ahead = new Vector3(MathF.Sin(Yaw), 0, MathF.Cos(Yaw));
            Stage?.Wakes.Add(new Wake(Spot + ahead * (0.45f * Moose.Size), velocity * 0.5f));
            Stage?.Wakes.Add(new Wake(Spot - ahead * (0.35f * Moose.Size), velocity * 0.4f));
        }
        _nextBubble -= dt;
        bool isUnderWater = _depth > AntlerDeep - 0.2f;
        if (isUnderWater && _nextBubble < 0)
        {
            _nextBubble = 0.22f + 0.3f * _rng.NextSingle();
            var nose = Spot + new Vector3(MathF.Sin(Yaw), 0, MathF.Cos(Yaw)) * (1.1f * Moose.Size);
            _water.Bubble(new Vector2(nose.X, nose.Z - 0.4f));
        }
        _dripping -= dt;
        if (_dripping > 0 && _rng.NextSingle() < 0.35f * _dripping)
            _water.Drip(Vector3.Transform(_moose.Head + new Vector3(0, -0.1f, 0.3f * _rng.NextSingle()), Placement));
    }

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        _water.Draw(renderer);
    }

    public override void Dispose()
    {
        base.Dispose();
        _water.Dispose();
    }
}
