using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Cameos.Beats;

namespace Birds3D.Cameos;

/// <summary>
/// A fox hears a vole under the snow, dives for it head first, and trots home with nothing but a snout full of snow.
/// <para>
/// On the first of April there is more to it. In Finnish the northern lights are called revontulet, fox fires: a fox
/// runs over the fells, and its tail sweeps the snow up into the sky. Elsewhere, and by day, its tail does other things
/// (see <see cref="ITailMagic"/>). On any other day that would only distract from the fox.
/// </para>
/// Needs a scene with snow and a <see cref="Stage.Track"/>.
/// </summary>
public sealed class DivingFox : AcrobaticFox
{
    const float TrotSpeed = 1.8f;           // meters per second
    const float CreepSpeed = 0.30f;
    const float LeapLength = 1.9f;          // meters

    readonly Vole _vole = new();
    ITailMagic? _magic;
    Flock? _flock;
    Vector3 _exit;

    bool _isMagicDay;
    bool _isSweeping;
    bool _isGone;
    bool _isNoticed;

    public override bool IsNoticed => _isNoticed;

    /// <summary>After some magic nobody looks at the fox any more. There is something better.</summary>
    public override Vector3 Position => _isGone && _magic != null ? _magic.Wonder : base.Position;

    /// <summary>It comes from the side where the birds are not, and leaves right past them.</summary>
    public override void Enter(Flock flock)
    {
        if (Stage?.Track is not var (left, right))
            throw new InvalidOperationException("The fox needs a scene with a Track.");
        _flock = flock;
        (Spot, _exit) = flock.Side == 0 ? (right, left) : (left, right);
        FaceAlong(_exit - Spot);
        Hole = Stage.OnGround(Direction.X * 1.2f, Spot.Z);
        // A little behind the fox, where we can see it, with its nose toward the legs.
        if (Stage.HasRealSizes) _vole.Size = Vole.RealSize;
        _vole.Spot = Hole - Direction * 0.95f + new Vector3(0, 0, 0.45f);
        _vole.Yaw = MathF.Sign(Direction.X) * 0.95f;
        _isMagicDay = Stage.Now.IsFirstOfApril;
        // Under northern lights the magic is there from the beginning: it holds its breath.
        if (_isMagicDay && Stage.Look.Aurora != null) _magic = ITailMagic.For(Stage, Chance);
    }

    // ---- The script ---------------------------------------------------------------------------------------

    protected override IEnumerator<Beat> Play()
    {
        // The nose goes in well ahead of the middle of the fox.
        var landing = Hole - Direction * (0.18f * Size);
        var launch = landing - Direction * LeapLength;

        // On its way to somewhere else. Then: a sound, no louder than a snowflake.
        WagTail(swing: 0.03f, beats: 1.3f);
        yield return Go(launch - Direction * 0.5f, TrotSpeed, FoxPose.Trot);
        WagTail(swing: 0.02f, beats: 0.25f);
        LookAt = Hole;
        yield return Stay(1.0f, FoxPose.Listen);
        yield return TiltHead(0.45f, seconds: 1.1f);
        yield return TiltHead(-0.45f, seconds: 1.3f);
        yield return TiltHead(0, seconds: 0.3f);
        yield return Go(launch, CreepSpeed, FoxPose.Creep, untilPawIsUp: true);
        yield return TiltHead(0.35f, seconds: 0.9f);

        // Certain now.
        _isNoticed = true;
        yield return TiltHead(0, seconds: 0.3f);
        yield return Stay(0.75f, FoxPose.Coiled, rate: 6);
        launch = Spot;
        yield return Dive(launch, landing);
        LookAt = null;
        WagTail(swing: 0.05f, beats: 1.6f);
        yield return KickAbout(1.6f);
        _vole.IsCurious = true;                         // who is making all that noise up there?
        yield return KickAbout(2.6f);
        _vole.IsCurious = false;
        yield return KickAbout(0.5f);
        yield return PullOut(1.1f);

        // Nothing. A great deal of nothing, and all of it on its face.
        yield return Stay(0.8f, FoxPose.Stand);
        YawGoal = MathF.Sign(Direction.X) * 0.75f;
        LookAt = Viewer;
        yield return Stay(1.5f, FoxPose.Stand);
        yield return Blink();
        yield return Stay(0.45f, FoxPose.Stand);
        yield return Blink();
        yield return Stay(0.9f, FoxPose.Stand);
        LookAt = null;
        yield return Shake(1.5f);
        LookAt = MiddleOfTheFlock();
        yield return Stay(1.2f, FoxPose.Stand);         // did anybody see that? Everybody saw that.
        LookAt = null;

        if (!_isMagicDay)
        {
            // Home, as if nothing had happened. The birds have seen enough, and the snow slides back into the hole.
            WagTail(swing: 0.03f, beats: 1.3f);
            yield return Go(_exit, TrotSpeed, FoxPose.Trot);
            _isNoticed = false;
            LetHeapSettle();
            yield return Wait(6);
            yield break;
        }

        // And now the thing it is really known for.
        StartSweeping();
        WagTail(swing: 0.21f, beats: 1.15f);
        yield return Go(_exit, TrotSpeed * 0.80f, FoxPose.Sweep);
        _isSweeping = false;
        _isGone = true;
        LetHeapSettle();
        yield return Wait(6.5f);                        // for everybody to watch what it left behind
        _magic?.End();
        yield return Wait(6);
    }

    void StartSweeping()
    {
        if (Stage is not { } stage) return;
        _isSweeping = true;
        _magic ??= ITailMagic.For(stage, Chance);
        _magic.Begin(Spot - Direction * 1.5f);
        _magic.Follow(Spot);
    }

    Vector3 MiddleOfTheFlock() => _flock is { } flock
        ? flock.Birds.Aggregate(Vector3.Zero, (sum, bird) => sum + bird.Position) / flock.Birds.Count
        : Viewer;

    // ---- All the time -------------------------------------------------------------------------------------

    protected override void Fidget(float dt)
    {
        base.Fidget(dt);
        if (_isSweeping) SweepUpTheSnow();
        _vole.Update(dt);
        if (_isGone) _magic?.SpreadOut(Direction.X);
        else _magic?.Follow(Spot);
        _magic?.Update(dt);
    }

    /// <summary>What flies off the brush is snow at first, and then it forgets to come down.</summary>
    void SweepUpTheSnow()
    {
        var tip = Vector3.Transform(Fox.TailTip, Placement);
        float side = MathF.Cos(TailPhase);                     // the way the tail is moving right now
        for (int i = 0; i < 3; i++)
        {
            var chance = new Vector3(Chance.NextSingle() - 0.5f, Chance.NextSingle(), Chance.NextSingle() - 0.5f);
            var velocity = -Direction * 0.6f + new Vector3(chance.X, 0.9f + 1.5f * chance.Y, 0.7f * side + chance.Z);
            if (i == 0) Snow.Throw(tip, velocity, 0.018f + 0.025f * chance.Y, 0.9f);
            else _magic?.ThrowSpark(tip + chance * 0.3f, velocity);
        }
    }

    // ---- Drawing ------------------------------------------------------------------------------------------

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        _magic?.Draw(renderer);
        _vole.Draw(renderer);
        DrawHeap(renderer);
    }

    public override void DrawTransparent(Renderer renderer) => _magic?.DrawTransparent(renderer);

    public override void Dispose()
    {
        base.Dispose();
        _magic?.Dispose();
    }
}
