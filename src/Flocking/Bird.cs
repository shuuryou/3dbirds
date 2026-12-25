using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// Hop: a short jump to a nearby perch. Launch: the first second in the air. Tumble: head over heels, after landing too
/// fast. Ski: on its heels over the water, after landing just right.
/// </summary>
public enum BirdMode { Perched, Hop, Launch, Fly, Land, Tumble, Ski }

/// <summary>
/// One bird: where it is, what it is doing, and how its body is posed. The flock moves it, <see cref="BirdAnimator"/>
/// poses it, and the properties at the end translate the result into what the graphics card needs.
/// </summary>
public sealed class Bird
{
    public const float TumbleSeconds = 0.65f;

    public required BirdSpecies Species { get; init; }
    public required BirdModel Model { get; init; }
    public BirdRig Rig => Model.Rig;

    /// <summary>Body length in meters.</summary>
    public required float Size { get; init; }

    /// <summary>
    /// Its size compared with the usual one, see <see cref="Stage.ShrinkageOf"/>. Shorter legs make shorter steps, so
    /// whoever is smaller also walks slower, or its feet would run and its head would shake.
    /// </summary>
    public float Shrinkage { get; init; } = 1;

    /// <summary>
    /// A random number per bird that makes it wander, flap and drift a little differently from the rest.
    /// </summary>
    public required float Character { get; init; }

    // Movement, in meters and seconds.
    public Vector3 Position;
    public Vector3 Velocity;
    public Vector3 Acceleration;
    public Quaternion Rotation = Quaternion.Identity;

    public BirdMode Mode { get; private set; } = BirdMode.Perched;
    public float ModeTime;                  // since the last change of mode
    public LandingCurve Curve;              // the path of a hop or a landing
    public Vector3? StumbleAt;              // where it touches the ground, if it is going to fall over its own feet

    // Only for birds that swim.
    public Vector3? SkiFrom;                // where its heels touch the water, if it is coming down on a lake
    public float SkiSeconds;                // from there until it floats
    public float PaddlingSpeed;             // meters per second
    public float WakeSpeed;                 // the same, but the water remembers it for a while

    // The perch it sits on or is about to land on.
    public int Side;
    public int PerchIndex;
    public Perch Perch;
    public float SittingYaw;                // radians; where it faces when sitting
    internal int? PromisedPerch;            // where it will land on the other side, if that is settled, see Choir
    internal bool IsWaitingItsTurn;         // others have to land first

    // Its part in the current crossing.
    public int PlaceInLine;
    public Vector3 PlaceInCloud;            // meters from the middle of the flock
    public Bird? Partner;                   // whom it follows, if it is the second half of a pair
    internal Huddle? Huddle;                // whom it sits pressed against, if it is such a bird
    public float PlaceInRow;                // meters along the branch, only in a huddle
    public float DepartureDelay;            // seconds until it follows the first bird
    public float AirTime;
    public float Haste = 1;                 // its speed compared with the flock; less while it passes the camera
    public Vector3? Escape;                 // the way it flees in its first second, if something scared it

    // Pose. Phases run in a circle, blends go from 0 to 1, angles are in radians.
    public float FlapPhase;
    public float FlapPower;
    public float WingOpenness;
    public float FlyingBlend;               // 0 is the perched pose, 1 the flying pose
    public float HeadYaw;
    public float HeadYawGoal;
    public float Peck;                      // counts down while it bows to pick at something
    public float BoundPhase;                // 0..1 through one bounce: flap, close, drop, flap again
    public float IdleTimer;
    public float StepsWalked;
    public float WalkShare;                 // 0 stands, 1 walks
    public float Stride = 1;                // the length of its steps, see Gait
    public float Running;                   // 0 walks, 1 runs
    public float Feeding;                   // 0 has its head up, 1 has it upside down in the water
    public float FeedingLeft;               // seconds until it comes up again
    public float OnOneLeg;                  // 0 stands on both, 1 has one drawn up into its feathers
    public bool RestsLeg;
    internal Feet? Feet;                    // for its footprints, once it has stood on the ground
    public float GlideTimer;
    public bool IsGliding;

    /// <summary>
    /// Somebody else decides what it does, such as a <see cref="Parade"/> or a cameo. It then does not look around,
    /// feed or wander off by itself. Taking off ends it.
    /// </summary>
    public bool IsUnderOrders;

    /// <summary>
    /// True as long as it needs the mesh with its head down, see <see cref="BirdModel"/>. That mesh knows no flight, so
    /// a bird that wants to leave has to come up first.
    /// </summary>
    public bool IsHeadDown => Feeding > 0.02f;

    /// <summary>Where its center is when its feet are on the perch, or when it floats there.</summary>
    public Vector3 Seat =>
        Perch.Position + new Vector3(0, Perch.IsAfloat ? Species.Shape.FloatHeight * Size : FootDrop, 0);

    public bool IsOnWater => Mode == BirdMode.Ski || Mode == BirdMode.Perched && Perch.IsAfloat;

    public Wake Wake => new(Position, new Vector3(MathF.Sin(SittingYaw), 0, MathF.Cos(SittingYaw)) * WakeSpeed);

    /// <summary>From the center of the body to the feet, in meters.</summary>
    public float FootDrop => Rig.LegDrop * Size;

    public bool IsLarge => Size > 0.8f;

    public void Enter(BirdMode mode)
    {
        Mode = mode;
        ModeTime = 0;
    }

    /// <summary>
    /// Flies over to another place while the flock rests, for a cameo. Its own perch stays reserved. Afterward it sits
    /// wherever <see cref="Perch"/> is moved to.
    /// </summary>
    public void FlyTo(Vector3 place) => FlyTo(new Perch(place, Vector3.UnitY));

    /// <param name="jump">How it takes off, in meters per second; normally almost straight up.</param>
    public void FlyTo(Perch perch, Vector3? jump = null)
    {
        Perch = perch;
        var way = Seat - Position;
        SittingYaw = MathF.Sign(way.X) * 0.9f;
        float seconds = 0.9f + way.Length() * 0.13f;
        var takeOff = jump ?? new Vector3(way.X * 0.15f, 3.5f, way.Z * 0.15f);
        Curve = new LandingCurve(Position, takeOff, Seat, new Vector3(way.X * 0.1f, -1.4f, 0), seconds);
        Enter(BirdMode.Land);
    }

    /// <summary>Up and down again, with a flutter.</summary>
    public void HopOnTheSpot(float height, float seconds)
    {
        // Halfway through, a curve that leaves and arrives at this speed is exactly that high.
        var leap = new Vector3(0, 4 * height / seconds, 0);
        Curve = new LandingCurve(Position, leap, Seat, -leap, seconds);
        Enter(BirdMode.Hop);
    }

    // ---- For the vertex shader (see Shaders/world.vert) -----------------------------------------------------

    /// <summary>
    /// (flap angle, wing openness, head yaw, flying blend), as uPose expects them. For a bird with its head down the
    /// last one is how far down.
    /// </summary>
    public Vector4 Pose
    {
        get
        {
            if (IsHeadDown) return new Vector4(0, 0, HeadYaw * (1 - Feeding), Feeding);
            var flight = Species.Flight;
            float beat = MathF.Sin(FlapPhase);
            float beatSpeed = MathF.Cos(FlapPhase);
            float flapAngle = flight.FlapAngle * beat * FlapPower + 0.10f + GlideArch;
            // Small birds pull their wings in a little on the way up.
            float tuck = flight.Bounding > 0.4f ? 0.22f * MathF.Max(beatSpeed, 0) * FlapPower : 0;
            float openness = Math.Clamp(WingOpenness - tuck, 0, 1);
            return new Vector4(flapAngle, openness, HeadYaw * (1 - FlyingBlend), FlyingBlend);
        }
    }

    /// <summary>How far the arm is raised at this moment because the wings are held still, in radians.</summary>
    float GlideArch => Species.Flight.GlideArch * (1 - MathF.Min(FlapPower, 1));

    public Gait Gait
    {
        get
        {
            var gait = Gait.At(StepsWalked, WalkShare, Stride, Running);
            if (Species.Flight.Waddle > 0) gait = gait with { Nod = 0 };
            if (SkiFrom != null) return new Gait(0, HeelsFirst, HeelsFirst);
            return OnOneLeg > 0 ? DrawUpLeg(gait) : gait;
        }
    }

    /// <summary>Both feet forward and up, like the undercarriage of a seaplane. In body lengths.</summary>
    static readonly Vector2 HeelsFirst = new(0.30f, 0.08f);

    /// <summary>The foot goes all the way up into the feathers of the belly, where it is warm.</summary>
    Gait DrawUpLeg(Gait gait)
    {
        var drawnUp = new Vector2(-0.10f, Species.Shape.LegLength * 0.78f) * OnOneLeg;
        bool isLeft = Character % 1 < 0.5f;
        return isLeft
            ? gait with { LeftFoot = gait.LeftFoot + drawnUp }
            : gait with { RightFoot = gait.RightFoot + drawnUp };
    }

    /// <summary>
    /// (shoulder x, shoulder y, elbow distance, angle of the outer wing), as uWing expects them. The outer half of
    /// the wing lags behind the inner half, which is what makes the beat look soft instead of mechanical.
    /// </summary>
    public Vector4 WingRig
    {
        get
        {
            float tipLag = -0.55f * Species.Flight.FlapAngle * MathF.Cos(FlapPhase) * FlapPower - 0.05f;
            // In a glide the hand hangs down from the raised arm, below level: the shape of a flat letter M.
            float handHangs = -1.9f * GlideArch;
            return new Vector4(Rig.Shoulder.X, Rig.Shoulder.Y, Rig.Elbow, tipLag + handHangs);
        }
    }

    /// <summary>
    /// Puts the model, which is 1 long and sits around the origin, into the world. A matrix holds any mix of
    /// scaling, turning and moving; multiplying joins them, from left to right.
    /// </summary>
    public Matrix4x4 Transform
    {
        get
        {
            var transform = Matrix4x4.CreateScale(Size);
            if (Peck > 0) transform *= Bow();
            if (Mode == BirdMode.Tumble) transform *= Somersault();
            if (WalkShare > 0 && Species.Flight.Waddle > 0) transform *= Waddle();
            if (Mode == BirdMode.Perched && Perch.IsAfloat) transform *= Bob();
            return transform
                * Matrix4x4.CreateFromQuaternion(Rotation)
                * Matrix4x4.CreateTranslation(Position + new Vector3(0, Bounce(), 0));
        }
    }

    /// <summary>
    /// The tip of the bill in the world, for a bird that stands and may be holding something. The shader turns the head
    /// about the neck; this does the same sum here.
    /// </summary>
    public Vector3 BillTip
    {
        get
        {
            var tip = Rig.Neck + Vector3.Transform(Rig.BillTip - Rig.Neck, Matrix4x4.CreateRotationY(HeadYaw));
            return Vector3.Transform(tip, Transform);
        }
    }

    /// <summary>Tips the bird forward: over its feet, or if it floats, around its own middle, head under water.
    /// </summary>
    Matrix4x4 Bow()
    {
        float depth = MathF.Sin(MathF.Min(Peck, 1) * MathF.PI);
        return Perch.IsAfloat
            ? Matrix4x4.CreateRotationX(depth * 1.15f)
            : AboutFeet(Matrix4x4.CreateRotationX(depth * 0.75f));
    }

    /// <summary>Even a lake without wind is never quite still. Only for the eye; the simulation ignores it.</summary>
    Matrix4x4 Bob()
    {
        float time = ModeTime * 1.5f + Character;
        return Matrix4x4.CreateFromYawPitchRoll(0, 0.022f * MathF.Sin(time), 0.030f * MathF.Sin(time * 0.77f))
            * Matrix4x4.CreateTranslation(0, 0.010f * Size * MathF.Sin(time * 1.31f), 0);
    }

    /// <summary>Leans over the foot that is on the ground: the left one in every even step, see <see cref="Gait"/>.
    /// </summary>
    Matrix4x4 Waddle()
    {
        float lean = MathF.Sin(StepsWalked * MathF.PI) * Species.Flight.Waddle * MathF.PI / 180;
        return AboutFeet(Matrix4x4.CreateRotationZ(-lean * WalkShare));
    }

    /// <summary>
    /// Matrices always turn around the origin, so first move the feet there, then turn, then move them back.
    /// </summary>
    Matrix4x4 AboutFeet(Matrix4x4 turn)
    {
        var feetToOrigin = new Vector3(0, FootDrop, 0);
        return Matrix4x4.CreateTranslation(feetToOrigin) * turn * Matrix4x4.CreateTranslation(-feetToOrigin);
    }

    /// <summary>
    /// Once around its own middle, and a little off the ground: the head needs more room than the feet.
    /// </summary>
    Matrix4x4 Somersault()
    {
        float progress = MathF.Min(ModeTime / TumbleSeconds, 1);
        float lift = 0.26f * Size * MathF.Sin(progress * MathF.PI);
        return Matrix4x4.CreateRotationX(progress * MathF.Tau) * Matrix4x4.CreateTranslation(0, lift, 0);
    }

    /// <summary>The up and down of bounding flight, in meters. Only for the eye; the simulation ignores it.</summary>
    float Bounce()
    {
        float strength = Mode is BirdMode.Fly ? MathF.Min(ModeTime, 1) : 0;
        return Species.Flight.Bounding * FlyingBlend * strength * 0.16f * MathF.Sin(BoundPhase * MathF.Tau);
    }
}
