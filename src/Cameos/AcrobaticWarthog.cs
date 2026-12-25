using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos;

/// <summary>
/// The numbers that a <see cref="Cameos.Warthog"/> has rehearsed: parading, standing on one leg, and ceasing to stand
/// on one leg, with the water that goes with it. When it does what is up to the story, see <see cref="LastInLine"/>.
/// </summary>
public abstract class AcrobaticWarthog : AnimalCameo
{
    protected const float Size = 1.0f;      // meters per animal unit; 75 cm at the shoulder
    const float UprightMiddle = 0.62f;      // height of its middle on one leg, in animal units
    const float LyingMiddle = 0.33f;

    static readonly Vector3 DropColor = Paint.Hex(0xFFBE9C);       // of the lake, with a little more light in it
    static readonly Vector3 RingColor = Paint.Hex(0xFFCBA8);

    readonly SnowSpray _drops = new(420, DropColor, glow: 0.55f, gravity: 9);
    readonly WaterRings _rings = new(14, level: 0, RingColor);
    Random _rng = new(1);
    float _speed;
    float _stepsBefore;                     // to notice when a foot comes down

    protected Warthog Warthog { get; }

    protected AcrobaticWarthog() : this(new Warthog()) { }

    AcrobaticWarthog(Warthog warthog) : base(warthog, Size) => Warthog = warthog;

    public override void Start(Stage stage, Random rng)
    {
        base.Start(stage, rng);
        _rng = rng;
    }

    /// <summary>A step in the direction it faces, with the legs of the parade.</summary>
    /// <param name="speed">Meters per second; it speeds up and slows down by itself.</param>
    protected void MoveOn(float speed, float dt)
    {
        _speed = Mathematics.EaseToward(_speed, speed, rate: 8, dt);
        Spot += Direction * _speed * dt;
        Warthog.StepPhase += _speed * dt / (WarthogPose.Parade.StepLength * Size);
    }

    // ---- On one leg ---------------------------------------------------------------------------------------

    /// <summary>The leg on our side, folded neatly.</summary>
    protected Beat LiftFrontLeg(float seconds, AnimalPose? pose = null)
    {
        float share = Warthog.BusyShare;
        return dt =>
        {
            var goal = pose ?? WarthogPose.Attention;
            TakePose(goal);
            share = Mathematics.EaseToward(share, 1, rate: 5, dt);
            Warthog.BusySide = NearSide;
            Warthog.BusyPaw = new Vector3(NearSide * 0.07f, 0.30f, goal.Length / 2 + 0.12f);
            Warthog.BusyShare = share;
            return (seconds -= dt) <= 0;
        };
    }

    /// <summary>Up it goes, and one hind leg after it. The other one has all the work.</summary>
    protected Beat RiseOnOneLeg(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            TakePose(WarthogPose.OnOneLeg, rate: 4);
            elapsed += dt;
            Warthog.BusyShare = Mathematics.EaseToward(Warthog.BusyShare, 0, rate: 6, dt);
            Warthog.StandOnFarLeg(NearSide, Mathematics.SmoothStep(0.45f, 1.2f, elapsed));
            Roll = 0.10f * MathF.Sin(elapsed * 5.5f) * Mathematics.SmoothStep(0.4f, 1, elapsed);
            return elapsed >= seconds;
        };
    }

    /// <summary>The great concentration.</summary>
    protected Beat StandOnOneLeg(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            TakePose(WarthogPose.OnOneLeg);
            elapsed += dt;
            float tremble = 0.010f * MathF.Sin(elapsed * 31);
            Roll = 0.055f * MathF.Sin(elapsed * 2.6f) + tremble;
            return elapsed >= seconds;
        };
    }

    /// <summary>
    /// Like a tree: so slowly at first that there is time to think about it. That is how everything falls that stands
    /// on a point, because the push grows with the tilt.
    /// </summary>
    protected Beat Topple(float seconds)
    {
        float elapsed = 0;
        float rollBefore = Roll;
        var foot = Spot;
        var away = new Vector3(0, 0, -1);                       // on its back, so that we can see all the legs
        return dt =>
        {
            TakePose(WarthogPose.OnOneLeg);
            elapsed += dt;
            float fallen = MathF.Pow(MathF.Min(elapsed / seconds, 1), 3.2f);
            float angle = fallen * MathF.PI * 0.5f;
            // The placement turns it about its middle. A falling tree turns about its foot, so the middle has to move.
            Roll = float.Lerp(rollBefore, 0, MathF.Min(elapsed * 4, 1)) + NearSide * angle;
            Spot = foot + away * (MathF.Sin(angle) * UprightMiddle * Size);
            Height = (MathF.Cos(angle) * UprightMiddle + fallen * LyingMiddle - UprightMiddle) * Size;
            return elapsed >= seconds;
        };
    }

    protected void Splash()
    {
        for (int i = 0; i < 330; i++)
        {
            float angle = _rng.NextSingle() * MathF.Tau;
            // Water that is pushed aside leaves at a slant: whatever flies far also flies high.
            float force = 0.35f + 0.65f * _rng.NextSingle();
            var speed = Mathematics.OnCircle(angle, 2.6f * force, 5.4f * force * (0.7f + 0.3f * _rng.NextSingle()));
            var from = Spot with { Y = 0.02f } + Mathematics.OnCircle(angle, 0.45f + 0.35f * _rng.NextSingle());
            _drops.Throw(from, speed, size: 0.009f + 0.014f * _rng.NextSingle(), life: 0.8f + 0.6f * _rng.NextSingle());
        }
        for (int i = 0; i < 4; i++)
            _rings.Add(Spot, speed: 1.6f, width: 0.16f - 0.03f * i, life: 2.4f, delay: 0.4f * i);
    }

    // ---- And down again -----------------------------------------------------------------------------------

    /// <summary>All four legs exactly as they were. One foot moves a little.</summary>
    protected Beat Lie(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float blink = MathF.Abs(elapsed - 0.9f) < 0.09f ? 0 : 1.1f;
            TakePose(WarthogPose.OnOneLeg with { EyesOpen = blink }, rate: 30);
            float twitch = 0.05f * MathF.Sin(elapsed * 22) * Mathematics.SmoothStep(1.1f, 1.3f, elapsed);
            Warthog.ShiftPaw(NearSide, isFront: false, new Vector3(NearSide * 0.05f, 0.40f + twitch, -0.36f));
            return elapsed >= seconds;
        };
    }

    protected Beat GetUp(float seconds)
    {
        float elapsed = 0;
        float roll = Roll;
        float height = Height;
        return dt =>
        {
            TakePose(WarthogPose.Sit, rate: 6);
            elapsed += dt;
            float left = 1 - Mathematics.SmoothStep(0, 1, elapsed / seconds);
            Roll = roll * left;
            Height = height * left;
            Warthog.StandOnFarLeg(NearSide, left);
            return elapsed >= seconds;
        };
    }

    protected Beat ShakeOff(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            TakePose(WarthogPose.Sit);
            LookAt = null;
            elapsed += dt;
            float strength = Mathematics.SmoothStep(0, 0.2f, elapsed)
                * Mathematics.SmoothStep(seconds, seconds - 0.3f, elapsed);
            Roll = 0.13f * strength * MathF.Sin(elapsed * 34);
            Warthog.HeadRoll = 0.5f * strength * MathF.Sin(elapsed * 34 + 1);
            for (int i = 0; i < 3; i++)
            {
                float angle = _rng.NextSingle() * MathF.Tau;
                _drops.Throw(Position + Mathematics.OnCircle(angle, 0.17f, 0.12f),
                    Mathematics.OnCircle(angle, 1.8f, 1.2f),
                    size: 0.014f, life: 0.6f);
            }
            return elapsed >= seconds;
        };
    }

    // ---- Every frame --------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        base.Update(dt);
        _drops.Update(dt);
        _rings.Update(dt);
    }

    /// <summary>A few drops and a ring for every foot that comes down.</summary>
    protected override void Fidget(float dt)
    {
        const int feetPerRound = 2;                             // it trots, so the feet land in pairs
        float steps = Warthog.StepPhase * feetPerRound;
        Warthog.TailSwing = 0.04f * MathF.Sin(Time * 9);
        if (MathF.Floor(steps) == MathF.Floor(_stepsBefore)) return;
        _stepsBefore = steps;
        var foot = Spot + Direction * 0.26f;
        _rings.Add(foot, speed: 0.6f, width: 0.05f, life: 0.9f);
        for (int i = 0; i < 5; i++)
        {
            var speed = Mathematics.OnCircle(_rng.NextSingle() * MathF.Tau, 0.7f, 0.9f + 0.8f * _rng.NextSingle());
            _drops.Throw(foot with { Y = 0.02f }, speed + Direction * _speed * 0.4f, size: 0.014f, life: 0.5f);
        }
    }

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        _drops.Draw(renderer);
    }

    public override void DrawTransparent(Renderer renderer) => _rings.DrawSheer(renderer, opacity: 0.13f);

    public override void Dispose()
    {
        base.Dispose();
        _drops.Dispose();
        _rings.Dispose();
    }
}
