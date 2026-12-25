using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos;

/// <summary>
/// A crane dances, all by itself. A fox that happens to pass takes the bow for an invitation, because among foxes that
/// is exactly what it is. The rest of the cranes look on from across the stream. Needs snow, and cranes.
/// </summary>
public sealed class Foxtrot : AnimalCameo
{
    const float Size = 0.72f;               // meters per animal unit; it reaches up to the belly of the crane
    const float TrotSpeed = 1.9f;           // meters per second
    const float Between = 2.35f;            // meters from the crane to the fox, so that two bows fit in between
    const float OutOfSight = 15;
    const float TwigLength = 0.45f;         // meters
    const float Gravity = 7;                // meters per second, per second; a little lazier than the real one

    // Where the crane dances (X, Z): clear of the stream and its reeds, and in front of the places where cranes rest.
    static readonly Vector2 FloorOnLeft = new(-5.4f, 13.5f);
    static readonly Vector2 FloorOnRight = new(10.8f, 9.5f);

    static readonly Vector3 Bark = Paint.Hex(0x5A4334);

    enum TwigPlace { OnGround, InBill, InAir, InSnout }

    readonly Fox _fox;
    Random _rng = new(0);
    DancingCrane? _crane;
    Vector3 _floor;                         // where the crane stands
    Vector3 _exit;
    bool _isNoticed;

    TwigPlace _twigPlace = TwigPlace.OnGround;
    Vector3 _twig;
    Vector3 _twigVelocity;
    float _twigAngle;                       // radians, about the line of sight

    public Foxtrot() : this(new Fox()) { }

    Foxtrot(Fox fox) : base(fox, Size) => _fox = fox;

    public override bool IsNoticed => _isNoticed;

    DancingCrane Crane => _crane ?? throw new InvalidOperationException("Start comes first.");

    public override void Start(Stage stage, Random rng)
    {
        base.Start(stage, rng);
        _rng = new Random(rng.Next());
        _crane = new DancingCrane(stage, _rng);
    }

    /// <summary>The dance is on the side where nobody rests, so that there is room, and an audience.</summary>
    public override void Enter(Flock flock)
    {
        if (Stage is not { } stage) throw new InvalidOperationException("Start comes first.");
        int side = flock.Side == 0 ? 1 : -1;                    // 1 is on the right
        var floor = side > 0 ? FloorOnRight : FloorOnLeft;
        _floor = stage.OnGround(floor.X, floor.Y);
        _exit = stage.OnGround(side * OutOfSight, floor.Y);
        Spot = _exit;
        FaceAlong(_floor - _exit);
        _twig = stage.OnGround(floor.X + side * 0.72f, floor.Y + 0.26f) + new Vector3(0, 0.05f, 0);
        _twigAngle = 0.12f;
        // Toward the fox, and a little toward us.
        Crane.FlyIn(_floor + new Vector3(-side * 13, 8, -9), _floor, yaw: side * 0.95f, seconds: 3.2f);
    }

    // ---- The script ---------------------------------------------------------------------------------------

    protected override IEnumerator<Beat> Play()
    {
        var besideCrane = _floor - Direction * Between;

        // One dancer, no music.
        yield return _ => Crane.IsSitting;
        yield return Beats.Wait(0.9f);
        yield return CraneBows(1.3f);
        yield return CraneLeaps(0.8f);
        yield return Beats.Wait(0.4f);
        yield return PickUpTwig();
        yield return TossTwig(new Vector3(0, 5.4f, 0));

        // Somebody on his way to somewhere else. It has to look twice.
        yield return Beats.Together(CraneLeaps(1.0f), Go(besideCrane - Direction * 3, TrotSpeed, FoxPose.Trot));
        LookAt = _floor + new Vector3(0, 1.0f, 0);
        yield return Beats.Together(CraneBows(1.5f), Go(besideCrane, TrotSpeed * 0.6f, FoxPose.Trot));
        yield return Stay(1.0f, FoxPose.Listen);

        // Elbows down, tail up: among foxes there is no politer way to ask.
        yield return FoxBows(1.5f);
        _isNoticed = true;
        Crane.LookAt(Spot);
        yield return Stay(1.5f, FoxPose.Stand);
        Crane.LookAt(Viewer);                                   // nobody mentioned this at the rehearsal
        yield return Stay(1.4f, FoxPose.Stand);
        Crane.LookAt(Spot);
        yield return Stay(0.5f, FoxPose.Stand);
        yield return CraneBows(1.4f);

        // You, then me. Then both.
        yield return CraneLeaps(0.9f);
        yield return FoxLeaps(0.7f);
        yield return CraneLeaps(1.05f);
        yield return FoxLeaps(0.95f);
        yield return Beats.Together(CraneBows(1.2f), FoxBows(1.2f));
        yield return Beats.Together(CraneLeaps(1.1f), FoxLeaps(1.1f));
        yield return Beats.Together(CraneLeaps(1.25f), FoxLeaps(1.25f));
        yield return Stay(0.5f, FoxPose.Stand);

        // The figure with the twig. The last one to have it wins.
        yield return PickUpTwig();
        yield return Beats.Together(TossTwig(ToSnout(seconds: 1.15f)), CatchTwig(seconds: 1.15f));
        LookAt = Viewer;
        Crane.LookAt(Viewer);
        yield return Stay(1.3f, FoxPose.Stand);
        yield return Beats.Together(CraneBows(1.7f), FoxBows(1.7f));
        yield return Stay(0.6f, FoxPose.Stand);

        // Home, with a souvenir.
        LookAt = null;
        Crane.LookAt(_exit);
        Direction = -Direction;
        YawGoal = Yaw + MathF.PI;
        yield return Stay(0.9f, FoxPose.Stand);
        yield return Beats.Together(Go(_exit, TrotSpeed, FoxPose.Sweep), CraneLeaves());
        yield return Beats.Wait(4);
    }

    // ---- What the crane does ------------------------------------------------------------------------------

    /// <summary>Slowly down, a moment of respect, and up again.</summary>
    Beat CraneBows(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float progress = elapsed / seconds;
            Crane.Bow = Mathematics.SmoothStep(0, 0.35f, progress) * Mathematics.SmoothStep(1, 0.65f, progress);
            Crane.WingsGoal = 0.35f * Crane.Bow;
            return elapsed >= seconds;
        };
    }

    /// <summary>The knees first, then up, and the wings only slow down the way back.</summary>
    /// <param name="height">In meters.</param>
    Beat CraneLeaps(float height)
    {
        const float crouch = 0.32f;         // seconds
        const float landing = 0.35f;
        float inAir = SecondsInAir(height);
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float progress = Math.Clamp((elapsed - crouch) / inAir, 0, 1);
            Crane.Height = height * 4 * progress * (1 - progress);
            Crane.Bow = 0.35f * Nod(elapsed, crouch);
            Crane.WingsGoal = progress is > 0 and < 0.9f ? 0.85f : 0;
            return elapsed >= crouch + inAir + landing;
        };
    }

    /// <summary>Down and up again within so many seconds, 0..1. No leap and no throw begins without it.</summary>
    static float Nod(float elapsed, float seconds) =>
        Mathematics.SmoothStep(0, seconds * 0.6f, elapsed) * Mathematics.SmoothStep(seconds, seconds * 0.7f, elapsed);

    /// <summary>How long something thrown up to this height stays in the air.</summary>
    static float SecondsInAir(float height) => 2 * MathF.Sqrt(2 * height / Gravity);

    Beat PickUpTwig()
    {
        const float seconds = 1.1f;
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            Crane.Bow = Mathematics.SmoothStep(0, 0.45f, elapsed) * Mathematics.SmoothStep(seconds, 0.6f, elapsed);
            if (elapsed > 0.5f) _twigPlace = TwigPlace.InBill;
            return elapsed >= seconds;
        };
    }

    /// <summary>A nod, and off it goes; over when it has come down somewhere.</summary>
    Beat TossTwig(Vector3 velocity)
    {
        const float windUp = 0.35f;
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            Crane.Bow = 0.4f * Nod(elapsed, windUp);
            if (elapsed < windUp) return false;
            if (_twigPlace == TwigPlace.InBill)
            {
                _twigPlace = TwigPlace.InAir;
                _twigVelocity = velocity;
            }
            return _twigPlace != TwigPlace.InAir;
        };
    }

    Beat CraneLeaves()
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            if (elapsed > 2.2f && Crane.IsSitting) Crane.Leave(Direction * 6 + new Vector3(0, 2.4f, -1.5f));
            return elapsed > 2.2f;
        };
    }

    // ---- What the fox does --------------------------------------------------------------------------------

    Beat FoxBows(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            TakePose(elapsed < seconds * 0.75f ? FoxPose.PlayBow : FoxPose.Stand, rate: 9);
            return elapsed >= seconds;
        };
    }

    /// <summary>Straight up on four legs, which is not how it is done, but it is done with conviction.</summary>
    Beat FoxLeaps(float height)
    {
        const float crouch = 0.32f;         // the same as the crane, or they could not leap together
        const float landing = 0.35f;
        float inAir = SecondsInAir(height);
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float progress = Math.Clamp((elapsed - crouch) / inAir, 0, 1);
            Height = height * 4 * progress * (1 - progress);
            Tilt = -0.45f * MathF.Sin(progress * MathF.PI);     // nose up, like the crane
            TakePose(elapsed < crouch ? FoxPose.Coiled : progress < 0.8f ? FoxPose.Leap : FoxPose.Stand, rate: 14);
            return elapsed >= crouch + inAir + landing;
        };
    }

    // ---- The twig -----------------------------------------------------------------------------------------

    const float CatchHeight = 0.7f;         // meters; how high the fox jumps for it

    /// <summary>
    /// The throw that arrives at a given place after a given time. Gravity takes its share on the way, so that much has
    /// to go up on top.
    /// </summary>
    Vector3 ToSnout(float seconds)
    {
        var goal = Snout + new Vector3(0, CatchHeight, 0);
        // Where the bill is when it lets go: about where it is now, with the head up.
        return (goal - Crane.BillTip) / seconds + new Vector3(0, Gravity * seconds / 2, 0);
    }

    Vector3 Snout
    {
        get
        {
            var turn = Matrix4x4.CreateFromYawPitchRoll(_fox.HeadYaw, _fox.Pose.HeadPitch + _fox.ExtraHeadPitch, 0);
            return Vector3.Transform(_fox.Head + Vector3.Transform(new Vector3(0, -0.055f, 0.21f), turn), Placement);
        }
    }

    /// <summary>Jumps so that the top of the leap and the twig are in the same place at the same time.</summary>
    Beat CatchTwig(float seconds)
    {
        const float windUp = 0.35f;         // of the crane
        float elapsed = 0;
        var leap = FoxLeaps(CatchHeight);
        float leapAt = windUp + seconds - 0.32f - SecondsInAir(CatchHeight) / 2;
        return dt =>
        {
            elapsed += dt;
            LookAt = _twig;
            if (elapsed >= windUp + seconds) _twigPlace = TwigPlace.InSnout;
            return elapsed >= leapAt && leap(dt);
        };
    }

    void MoveTwig(float dt)
    {
        switch (_twigPlace)
        {
            case TwigPlace.InBill:
                _twig = Crane.BillTip;
                break;
            case TwigPlace.InSnout:
                _twig = Snout;
                break;
            case TwigPlace.InAir:
                _twigVelocity.Y -= Gravity * dt;
                _twig += _twigVelocity * dt;
                _twigAngle += 9 * dt;
                float ground = (Stage?.Ground(_twig.X, _twig.Z) ?? 0) + 0.05f;
                if (_twig.Y > ground || _twigVelocity.Y > 0) break;
                _twig.Y = ground;
                _twigPlace = TwigPlace.OnGround;
                break;
        }
        // Held, it hangs crosswise; on the ground, it lies.
        if (_twigPlace != TwigPlace.InAir)
            _twigAngle = Mathematics.EaseToward(_twigAngle % MathF.PI, 0.12f, rate: 12, dt);
    }

    // ---- All the time -------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        base.Update(dt);
        Crane.Update(dt);
        MoveTwig(dt);
    }

    protected override void Fidget(float dt)
    {
        bool isHappy = PoseGoal.TailRise > 0;
        _fox.TailSwing = isHappy ? 0.16f * MathF.Sin(Time * 13) : 0.05f * MathF.Sin(Time * 3);
    }

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        Crane.Draw(renderer);
        // Held across, it is seen from the end; so it always lies a little askew.
        var along = new Vector3(MathF.Cos(_twigAngle) * 0.9f, MathF.Sin(_twigAngle), 0.35f) * (TwigLength / 2);
        renderer.DrawRod(_twig - along, _twig + along, 0.016f, Bark);
        renderer.DrawRod(_twig + along * 0.2f, _twig + along * 0.7f + new Vector3(0, 0.09f, 0), 0.011f, Bark);
    }
}
