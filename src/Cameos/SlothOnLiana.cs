using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Cameos.Beats;

namespace Birds3D.Cameos;

/// <summary>
/// Everybody else passes through. The sloth is already there: that mossy lump on the liana, all this time. When its
/// turn comes it wakes up, climbs a good arm's length, discovers the audience, and waves. This takes most of a minute,
/// and somewhere halfway a macaw can no longer bear to watch.
/// </summary>
/// <param name="liana">What it hangs from.</param>
/// <param name="start">Where on the liana it sleeps, from 0 to 1.</param>
public sealed class SlothOnLiana(Liana liana, float start) : Cameo
{
    const float StepLength = 0.47f;         // meters, for a sloth of the usual size
    const float StepSeconds = 1.9f;
    const float LookAhead = MathF.PI / 2;   // radians, see Sloth.HeadYaw
    const float SideGlance = 0.95f;         // far enough to look at the macaw, not so far that we lose its face
    const float MacawAhead = 1.75f;         // meters in front of the sloth, where the macaw comes down

    Sloth _sloth = new(Sloth.UsualSize);
    ImpatientMacaw? _macaw;
    Screenplay? _slothScript;
    Screenplay? _macawScript;
    Vector3 _viewer;
    Vector3 _macawSpot;
    int _flockSide;                         // -1 if the flock is on the left, 1 on the right
    float _wave;                            // -1 to 1 through the wave
    bool _isWaving;
    bool _isMacawWelcome;
    bool _isDone;
    bool _isAwake;

    public override bool IsAlwaysThere => true;
    public override bool IsNoticed => _isAwake;
    public override bool Done => _isDone;
    public override Vector3 Position => _sloth.Head;

    public override void Start(Stage stage, Random rng)
    {
        _viewer = stage.View.Eye;
        _sloth = Sloth.For(stage);
        _macaw = new ImpatientMacaw(stage, rng);
        // Asleep, all four hold on close together.
        _sloth.NearHand.Grip = OnLiana(0.14f * _sloth.Shrinkage);
        _sloth.FarHand.Grip = OnLiana(0.05f * _sloth.Shrinkage);
        _sloth.NearFoot.Grip = OnLiana(-0.05f * _sloth.Shrinkage);
        _sloth.FarFoot.Grip = OnLiana(-0.14f * _sloth.Shrinkage);
        _sloth.Update(0);
    }

    /// <summary>A place on the liana, in meters from where the sloth slept.</summary>
    Vector3 OnLiana(float meters) => liana.PointAt(start + meters / Vector3.Distance(liana.From, liana.To));

    public override void Enter(Flock flock)
    {
        _flockSide = flock.Side == 0 ? -1 : 1;
        _slothScript = new Screenplay(PlaySloth());
        // Two scripts that run side by side, because these two do not live at the same speed.
        _macawScript = new Screenplay(PlayMacaw(_macaw ?? throw new InvalidOperationException("Start comes first.")));
    }

    public override void Update(float dt)
    {
        _slothScript?.Play(dt);
        _macawScript?.Play(dt);
        if (_isWaving) _sloth.NearHand.Hand = WavingHand();
        _sloth.Update(dt);
        _macaw?.Update(dt);
    }

    /// <summary>Before its turn it only breathes. Afterward it carries on, whoever is still watching.</summary>
    public override void Idle(float dt) => Update(dt);

    // ---- The sloth ----------------------------------------------------------------------------------------

    IEnumerator<Beat> PlaySloth()
    {
        yield return Wait(0.8f);
        _isAwake = true;
        // It unrolls. One hand is already on its way.
        yield return Together(
            Reach(_sloth.NearHand, StepLength, seconds: 4.6f),
            Slide(4.6f, _sloth.Curl, 0, value => _sloth.Curl = value),
            Slide(4.6f, _sloth.HeadYaw, LookAhead, value => _sloth.HeadYaw = value));
        yield return Reach(_sloth.FarFoot, StepLength * 0.3f, StepSeconds);
        yield return Reach(_sloth.FarHand, StepLength, StepSeconds);
        yield return Reach(_sloth.NearFoot, StepLength * 0.8f, StepSeconds);

        // Full speed.
        yield return Reach(_sloth.NearHand, StepLength, StepSeconds);
        yield return Reach(_sloth.FarFoot, StepLength, StepSeconds);

        // Was there somebody? It takes a while before the question arrives, and longer before the head does.
        yield return Wait(0.9f);
        yield return Slide(3.2f, LookAhead, YawTo(_viewer), value => _sloth.HeadYaw = value);
        yield return Blink(1.5f);
        yield return Slide(2.2f, 0, 1, value => _sloth.Smile = value);

        // It would like to say hello.
        _isMacawWelcome = true;
        _isWaving = true;
        _wave = -1;
        yield return Together(
            Slide(5, 0, 1, value => _sloth.NearHand.Free = value),
            Slide(5, 0, 0.14f, value => _sloth.HeadRoll = value));
        yield return Slide(6, -1, 1, value => _wave = value);                   // hel...

        // Something red was here just now. It is worth a look.
        yield return Together(
            Slide(4.5f, 1, -1, value => _wave = value),                         // ...lo
            Slide(4.5f, YawTo(_viewer), SideGlance, value => _sloth.HeadYaw = value),
            Slide(4.5f, 0, -0.42f, value => _sloth.HeadPitch = value),
            Slide(4.5f, _sloth.Smile, 0.25f, value => _sloth.Smile = value));
        yield return Wait(0.7f);
        yield return Slide(1.1f, 1, 1.45f, value => _sloth.EyesOpen = value);   // a parrot!
        yield return Together(
            Slide(2.4f, 0.25f, 1, value => _sloth.Smile = value),
            Slide(4, -1, 1, value => _wave = value));
        _isDone = true;

        // The flock may do as it likes now, but the sloth has not finished. It has manners.
        yield return Slide(4, 1, -1, value => _wave = value);
        yield return Together(
            Slide(4, SideGlance, YawTo(_viewer), value => _sloth.HeadYaw = value),
            Slide(4, -0.42f, 0, value => _sloth.HeadPitch = value),
            Slide(4, 1.45f, 1, value => _sloth.EyesOpen = value));
        yield return Slide(5, -1, 1, value => _wave = value);
        yield return Slide(5, 1, 0, value => _sloth.NearHand.Free = value);
        _isWaving = false;
        yield return Together(
            Slide(7, 1, 0.05f, value => _sloth.EyesOpen = value),
            Slide(7, 1, 0.2f, value => _sloth.Smile = value),
            Slide(7, 0, 0.16f, value => _sloth.HeadPitch = value));             // what a day
    }

    // ---- The macaw ----------------------------------------------------------------------------------------

    IEnumerator<Beat> PlayMacaw(ImpatientMacaw macaw)
    {
        yield return _ => _isMacawWelcome;
        yield return Wait(1.6f);
        _macawSpot = OnLiana(MacawAhead) + new Vector3(0, liana.Radius * 0.9f, 0);
        macaw.FlyIn(_macawSpot + new Vector3(_flockSide * 17, 3.5f, -7), _macawSpot, yaw: -0.85f, seconds: 3.1f);
        yield return _ => macaw.IsSitting;

        // Is it... waving? At whom? How long is this going to take?
        yield return Stare(macaw, () => _sloth.Head, 1.5f);
        yield return Stare(macaw, () => _viewer, 0.9f);
        yield return Stare(macaw, () => _sloth.NearHand.Place, 1.3f);

        // Like this. Look.
        macaw.LookAt(_viewer);
        macaw.FootGoal = 1;
        yield return Wait(0.4f);
        yield return Slide(1.5f, 0, 4 * MathF.Tau, value => macaw.WavePhase = value);
        macaw.FootGoal = 0;
        yield return Wait(0.3f);
        yield return Stare(macaw, () => _sloth.Head, 0.7f);
        macaw.Leave(new Vector3(_flockSide * 7.5f, 2.6f, -2.2f));
        yield return Wait(5);
        macaw.Vanish();
    }

    static Beat Stare(ImpatientMacaw macaw, Func<Vector3> at, float seconds) => dt =>
    {
        macaw.LookAt(at());
        return (seconds -= dt) <= 0;
    };

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    /// <summary>One paw lets go, moves ahead below the liana, and hooks on again.</summary>
    Beat Reach(Sloth.Paw paw, float meters, float seconds)
    {
        float elapsed = 0;
        Vector3? from = null;
        var to = Vector3.Zero;
        return dt =>
        {
            if (from == null)
            {
                from = paw.Grip;
                to = OnLiana(MetersAt(paw.Grip) + meters * _sloth.Shrinkage);
            }
            elapsed += dt;
            float progress = Mathematics.SmoothStep(0, seconds, elapsed);
            paw.Grip = Vector3.Lerp(from.Value, to, progress);
            // The hand hangs open below the grip in the middle of the move.
            paw.Hand = paw.Grip + _sloth.OpenHand;
            paw.Free = MathF.Sin(progress * MathF.PI);
            return elapsed >= seconds;
        };
    }

    /// <summary>The other way around: how far along the liana is this place?</summary>
    float MetersAt(Vector3 place)
    {
        float share = (place.X - liana.From.X) / (liana.To.X - liana.From.X);
        return (share - start) * Vector3.Distance(liana.From, liana.To);
    }

    /// <summary>The lids need a moment to come down, and another to remember that they should go up again.</summary>
    Beat Blink(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float half = seconds * 0.45f;
            float shut = Mathematics.SmoothStep(0, half, elapsed)
                * Mathematics.SmoothStep(seconds, seconds - half, elapsed);
            _sloth.EyesOpen = 1 - shut;
            return elapsed >= seconds;
        };
    }

    // ---- Details ------------------------------------------------------------------------------------------

    /// <summary>The elbow stays where it is and the forearm swings, between nearly upright and nearly level.</summary>
    Vector3 WavingHand()
    {
        float angle = float.Lerp(0.62f, 1.62f, (_wave + 1) / 2);
        var fromShoulders = new Vector3(0.38f, -0.26f, 0.38f)
            + new Vector3(MathF.Sin(angle), MathF.Cos(angle), 0.10f) * 0.52f;
        return _sloth.Shoulders + fromShoulders * Sloth.UsualSize * _sloth.Shrinkage;
    }

    float YawTo(Vector3 point)
    {
        var line = point - _sloth.Head;
        return MathF.Atan2(line.X, line.Z);
    }

    public override void Draw(Renderer renderer)
    {
        _sloth.Draw(renderer);
        _macaw?.Draw(renderer);
    }

    public override void Dispose() => _sloth.Dispose();
}
