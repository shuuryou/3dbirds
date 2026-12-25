using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// The numbers that a <see cref="Cameos.Fox"/> has rehearsed: listening, diving head first into the snow, and getting
/// out again. When it does what is up to the story, see <see cref="DivingFox"/>.
/// </summary>
public abstract class AcrobaticFox : AnimalCameo
{
    protected const float Size = 0.72f;     // meters per animal unit: half a meter at the shoulder, a fine red fox
    const float LeapHeight = 1.15f;         // meters
    const float LeapSeconds = 0.90f;
    const float StuckDepth = -0.38f * Size; // Height, when all in front of the hips is under the snow
    const float StuckTilt = 1.32f;          // radians; a quarter turn is 1.57

    static readonly Vector3 SnowColor = Hex(0xE4ECFA);

    float _heap;                            // the snow around the hole, 0..1
    float _heapGoal;
    float _headRollGoal;                    // radians
    float _headRollRate = 9;
    float _tailSwing;                       // radians per joint
    float _tailBeats = 0.3f;                // per second

    protected Fox Fox { get; }
    protected SnowSpray Snow { get; } = new(count: 260, Hex(0xF2F6FF), glow: 0.10f, gravity: 7);
    protected Random Chance { get; private set; } = new(0);

    /// <summary>Where it goes into the snow.</summary>
    protected Vector3 Hole { get; set; }
    protected float TailPhase { get; private set; }

    protected AcrobaticFox() : this(new Fox()) { }

    AcrobaticFox(Fox fox) : base(fox, Size) => Fox = fox;

    public override void Start(Stage stage, Random rng)
    {
        base.Start(stage, rng);
        Chance = new Random(rng.Next());
    }

    protected void WagTail(float swing, float beats) => (_tailSwing, _tailBeats) = (swing, beats);

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    /// <summary>
    /// One ear lower than the other: the sound reaches them at different times, and that tells it how deep the vole
    /// is.
    /// </summary>
    protected Beat TiltHead(float radians, float seconds) => dt =>
    {
        _headRollGoal = radians;
        return (seconds -= dt) <= 0;
    };

    protected Beat Blink()
    {
        float left = 0.16f;
        return dt =>
        {
            TakePose(FoxPose.Stand with { EyesOpen = 0 }, rate: 40);
            return (left -= dt) <= 0;
        };
    }

    /// <summary>A parabola, like anything thrown, with the nose always in the direction of the flight.</summary>
    protected Beat Dive(Vector3 from, Vector3 to)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float progress = MathF.Min(elapsed / LeapSeconds, 1);
            TakePose(progress < 0.45f ? FoxPose.Leap : FoxPose.Dive, rate: progress < 0.1f ? 25 : 11);
            Spot = Vector3.Lerp(from, to, progress);
            Height = StuckDepth * progress + LeapHeight * 4 * progress * (1 - progress);
            float turn = Mathematics.SmoothStep(0.08f, 1, progress);
            Tilt = float.Lerp(-0.85f, StuckTilt, turn) * Mathematics.SmoothStep(0, 0.10f, progress);
            if (progress < 1) return false;
            Splash();
            return true;
        };
    }

    void Splash()
    {
        _heapGoal = 1;
        Fox.SnowOnFace = 1;
        for (int i = 0; i < 200; i++)
        {
            var around = Mathematics.OnCircle(Chance.NextSingle() * MathF.Tau, 0.12f + 0.18f * Chance.NextSingle());
            var velocity = around * (2 + 3 * Chance.NextSingle())
                + new Vector3(0, 1 + 3 * Chance.NextSingle(), 0);
            Snow.Throw(Hole + around, velocity, size: 0.015f + 0.040f * Chance.NextSingle(),
                life: 0.8f + 0.7f * Chance.NextSingle());
        }
    }

    /// <summary>Head first in the snow, and the hind legs know nothing about it yet.</summary>
    protected Beat KickAbout(float seconds) => dt =>
    {
        TakePose(FoxPose.Stuck, rate: 8);
        Fox.StepPhase += dt * 1.9f;
        Tilt = StuckTilt + 0.05f * MathF.Sin(Time * 9);
        Roll = 0.10f * MathF.Sin(Time * 6);
        return (seconds -= dt) <= 0;
    };

    protected Beat PullOut(float seconds)
    {
        float elapsed = 0;
        var from = Spot;
        return dt =>
        {
            elapsed += dt;
            // Two tugs that lead nowhere, and then all at once.
            float progress = elapsed / seconds;
            float tugs = 0.12f * MathF.Sin(progress * MathF.Tau * 2) * (1 - progress);
            float share = Mathematics.SmoothStep(0.35f, 1, progress) + tugs;
            TakePose(progress < 0.5f ? FoxPose.Stuck with { StepLength = 0 } : FoxPose.Stand, rate: 7);
            Spot = from - Direction * (0.40f * Size * share);
            Height = StuckDepth * (1 - share);
            Tilt = StuckTilt * (1 - share);
            Roll *= MathF.Exp(-6 * dt);
            if (progress < 1) return false;
            Height = Tilt = Roll = 0;
            return true;
        };
    }

    /// <summary>
    /// It starts at the nose and arrives at the tail last. Snow flies off in all directions, most of it from the face.
    /// </summary>
    protected Beat Shake(float seconds)
    {
        const float shakesPerSecond = 5.5f;
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            TakePose(FoxPose.Stand with { HeadUp = 0.10f, HeadPitch = 0.25f, EyesOpen = 0, EarsBack = 0.3f });
            _headRollRate = 40;
            float strength = Mathematics.SmoothStep(0, 0.2f, elapsed)
                * Mathematics.SmoothStep(seconds, seconds - 0.4f, elapsed);
            float swing = elapsed * shakesPerSecond * MathF.Tau;
            _headRollGoal = 1.1f * strength * MathF.Sin(swing);        // it never quite gets there
            Roll = 0.20f * strength * MathF.Sin(swing - 1.1f);
            Fox.HipShift = 0.03f * strength * MathF.Sin(swing - 2.2f);
            Fox.SnowOnFace = 1 - Mathematics.SmoothStep(0.2f, 0.75f * seconds, elapsed);
            if (strength > 0.4f) ThrowOffSnow();
            if (elapsed < seconds) return false;
            Roll = _headRollGoal = Fox.HipShift = 0;
            return true;
        };
    }

    void ThrowOffSnow()
    {
        var head = Vector3.Transform(Fox.Head, Placement);
        var sideways = Mathematics.OnCircle(Chance.NextSingle() * MathF.Tau, 0.6f + 1.2f * Chance.NextSingle());
        Snow.Throw(head + sideways * 0.05f, sideways + new Vector3(0, 0.9f + 1.4f * Chance.NextSingle(), 0),
            0.013f + 0.025f * Chance.NextSingle(), 0.6f);
    }

    // ---- All the time -------------------------------------------------------------------------------------

    protected void LetHeapSettle() => _heapGoal = 0;

    protected override void Fidget(float dt)
    {
        TailPhase += _tailBeats * MathF.Tau * dt;
        Fox.TailSwing = _tailSwing * MathF.Sin(TailPhase);
        Fox.HeadRoll = Mathematics.EaseToward(Fox.HeadRoll, _headRollGoal, rate: _headRollRate, dt);
        _heap = Mathematics.EaseToward(_heap, _heapGoal, rate: _heapGoal > 0 ? 16 : 0.7f, dt);
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        Snow.Update(dt);
    }

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        Snow.Draw(renderer);
    }

    /// <summary>
    /// The snow that had to make room for a fox lies around the hole. In animal units, so that it always fits the fox.
    /// </summary>
    protected void DrawHeap(Renderer renderer)
    {
        if (_heap < 0.02f) return;
        const int lumps = 9;
        for (int i = 0; i < lumps; i++)
        {
            float uneven = 0.75f + 0.5f * MathF.Abs(MathF.Sin(i * 2.7f));
            var spot = Hole + Mathematics.OnCircle(i * MathF.Tau / lumps, 0.33f, -0.026f) * Size;
            var size = new Vector3(0.16f, 0.09f * uneven, 0.13f) * (_heap * Size);
            renderer.DrawBall(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(spot),
                new Vector4(SnowColor, 1));
        }
        var pit = Matrix4x4.CreateScale(new Vector3(0.27f, 0.026f, 0.24f) * (_heap * Size))
            * Matrix4x4.CreateTranslation(Hole);
        renderer.DrawBall(pit, new Vector4(SnowColor * 0.55f, 1));
    }

    public override void Dispose()
    {
        base.Dispose();
        Snow.Dispose();
    }
}
