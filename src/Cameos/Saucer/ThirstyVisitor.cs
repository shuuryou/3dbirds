using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Cameos.Beats;

namespace Birds3D.Cameos.Saucer;

/// <summary>
/// First contact. Somebody has come across half the galaxy for a cold drink, has parked properly, has paid, and gets
/// nothing. There are civilizations that would now start a war. This one kicks the machine, thinks about it, and then
/// remembers that it has a tractor beam. Needs a scene with a <see cref="VendingMachine"/>, and a
/// <see cref="Stage.Track"/> from the middle of a parking place to the machine.
/// </summary>
public sealed class ThirstyVisitor : Cameo
{
    const float HoverHeight = 7.0f;             // of the belly, above the machine
    const float LiftHeight = 1.7f;              // how high the machine is picked up

    readonly FlyingSaucer _saucer = new();
    readonly Visitor _pilot = new();
    readonly SodaCan _can = new();
    SaucerEffects? _effects;
    Stage? _stage;
    MachineInBeam? _machine;
    Screenplay? _script;
    Vector3 _bay;                               // on the ground, the middle of the parking place
    Vector3 _machineSpot;
    Vector3 _watched;                           // what everybody looks at
    float _coin;                                // 0 is in the pocket, 1 in the hand
    bool _isAboard = true;
    bool _holdsCan;
    float _raised;                          // 0 the can is in front of its chest, 1 it says cheers

    public override bool Done => _script is { IsOver: true };
    public override Vector3 Position => _watched;

    public override void Start(Stage stage, Random rng)
    {
        _stage = stage;
        var machine = stage.Movables.OfType<VendingMachine>().FirstOrDefault();
        if (machine == null || stage.Track is not var (bay, machineSpot))
            throw new InvalidOperationException("The visitor needs a scene with a vending machine and a Track.");
        _machine = new MachineInBeam(machine);
        _bay = bay;
        _machineSpot = machineSpot;
        _effects = new SaucerEffects(_saucer, stage, new Random(rng.Next()));
        // It comes from behind the mountains.
        _saucer.Appear(new Vector3(-70, 46, -360));
        _watched = _saucer.Position;
    }

    public override void Enter(Flock flock)
    {
        if (_machine == null || _effects == null || _stage == null) return;
        _effects.IsSaucerHere = true;
        _script = new Screenplay(Play(_machine, _effects, _stage.View.Eye));
    }

    // ---- The script ---------------------------------------------------------------------------------------

    IEnumerator<Beat> Play(MachineInBeam machine, SaucerEffects effects, Vector3 viewer)
    {
        // A light over the mountains. One more star, one would think, but this one is coming down.
        _pilot.YawGoal = _pilot.Yaw = 0.5f;
        yield return _saucer.FlyAlong(7.5f,
            [_saucer.Position, new(-26, 25, -150), new(9, 13, -34), new(1.5f, 8.2f, 5.5f),
                _bay + new Vector3(0.4f, 4.2f, 0.2f)]);

        // Parking. The white lines are there for everybody.
        _saucer.Indicator = Indicator.Left;
        _saucer.HasLegsOut = true;
        yield return Together(LookAround(1.3f, _bay), Wait(1.3f));
        var crooked = _bay + new Vector3(1.25f, FlyingSaucer.LegRoom, 0.5f);
        yield return _saucer.FlyTo(crooked, 1.9f);
        yield return Together(effects.PuffOfDust(), Wait(0.9f));
        yield return LookAround(0.9f, crooked + new Vector3(1.5f, -1, 2));          // no. Not like that
        var straight = _bay + new Vector3(0, FlyingSaucer.LegRoom, 0);
        yield return _saucer.FlyTo(crooked + new Vector3(-0.2f, 0.8f, 0), 0.8f);
        yield return _saucer.FlyTo(straight + new Vector3(0, 0.8f, 0), 1.0f);
        yield return _saucer.FlyTo(straight, 0.9f);
        yield return Together(effects.PuffOfDust(), Wait(0.5f));
        _saucer.Indicator = Indicator.None;
        _pilot.LookAt = null;

        yield return RideTheBeam(effects, from: _saucer.Cockpit.Y, to: 0, seconds: 1.9f);
        _saucer.IsBeaming = false;
        var atMachine = StandingPlace(machine);
        yield return _pilot.WalkTo(Vector3.Lerp(_bay, atMachine, 0.40f), speed: 1.45f);

        // Without looking back, one arm in the air: locked. Nobody will steal it here, but one never knows.
        _pilot.Reach = _pilot.Spot + new Vector3(-0.35f, 2.2f, 0.9f);
        yield return Together(_pilot.WalkTo(Vector3.Lerp(_bay, atMachine, 0.55f), speed: 0.9f), Wait(0.5f));
        yield return _saucer.Blip(times: 2);
        _pilot.Reach = null;
        yield return _pilot.WalkTo(atMachine, speed: 1.45f);

        // One coin. It has the right money, it has been saving.
        var slot = machine.ToWorld(VendingMachine.CoinSlot);
        yield return _pilot.TurnTo(YawToward(slot), 0.5f);
        _pilot.LookAt = slot;
        yield return Slide(0.35f, 0, 1, value => _coin = value);
        _pilot.Reach = slot + new Vector3(0.02f, -0.02f, 0.10f);
        yield return Wait(0.9f);
        _coin = 0;
        _pilot.Reach = null;
        machine.Flicker(0.5f);
        yield return Wait(0.6f);
        machine.IsOn = false;                                   // gulp
        yield return Wait(1.0f);
        machine.IsOn = true;
        var hatch = machine.ToWorld(VendingMachine.Hatch);
        _pilot.LookAt = hatch;
        _pilot.LeanGoal = 0.42f;
        yield return Wait(1.5f);
        _pilot.LeanGoal = 0;
        _pilot.LookAt = machine.Middle;
        _pilot.HeadRollGoal = 0.30f;
        yield return Wait(1.0f);
        _pilot.HeadRollGoal = 0;

        // Did you see that?
        yield return TurnToTheViewer(viewer, 2.4f);

        _pilot.LookAt = hatch;
        yield return _pilot.TurnTo(YawToward(slot), 0.7f);
        yield return Slide(0.55f, 0, -0.75f, value => _pilot.Kick = value);
        yield return Slide(0.13f, -0.75f, 0.85f, value => _pilot.Kick = value);
        machine.Knock();
        yield return Slide(0.5f, 0.85f, 0, value => _pilot.Kick = value);
        yield return Wait(1.5f);                                // it hums. It goes on humming

        // Very well.
        _pilot.LookAt = null;
        yield return Together(_pilot.WalkTo(_bay, speed: 1.75f), After(2.2f, _saucer.Blip(times: 1)));
        yield return RideTheBeam(effects, from: 0, to: _saucer.Cockpit.Y, seconds: 1.5f);
        _isAboard = true;
        _saucer.IsBeaming = false;
        _saucer.Indicator = Indicator.Right;                    // even now
        yield return Wait(0.7f);
        yield return Together(_saucer.FlyTo(_bay + new Vector3(0, 5.6f, 0), 1.6f), effects.PuffOfDust());
        _saucer.HasLegsOut = false;
        var above = _machineSpot + new Vector3(0, HoverHeight, 0);
        yield return _saucer.FlyTo(above, 2.4f);
        _saucer.Indicator = Indicator.None;
        _pilot.LookAt = _machineSpot;

        // Now then. Up, over, and out with it.
        _watched = machine.Middle;
        _saucer.BeamFoot = 0;
        _saucer.IsBeaming = true;
        yield return Wait(0.8f);
        yield return Together(
            Slide(1.5f, 0, LiftHeight, value => machine.Height = value),
            After(0.6f, Slide(1.4f, 0, MathF.PI, value => machine.Roll = value)));
        yield return Wait(0.35f);
        yield return ShakeIt(effects, machine, seconds: 1.5f);
        _can.Drop(machine.ToWorld(VendingMachine.Hatch + new Vector3(0, 0, 0.15f)), new Vector3(0.75f, 0.5f, 1.1f));
        yield return ShakeIt(effects, machine, seconds: 0.35f);
        yield return Wait(1.3f);

        // Everything goes back to where it was. More or less.
        yield return Together(
            Slide(1.3f, MathF.PI, MathF.Tau, value => machine.Roll = value),
            Slide(1.6f, 0, MathF.PI + 0.12f, value => machine.Turn = value),
            After(0.9f, Slide(1.2f, LiftHeight, 0, value => machine.Height = value)));
        machine.Knock();
        yield return Together(effects.PuffOfDust(), Wait(0.7f));
        yield return Slide(0.6f, MathF.PI + 0.12f, MathF.PI, value => machine.Turn = value);        // neatly, please
        yield return Wait(0.4f);

        // It paid for one, so it takes one.
        _watched = _can.Position;
        yield return _saucer.FlyTo(_can.Position with { Y = HoverHeight }, 1.0f);
        yield return LiftTheCan(effects, 1.7f);
        _saucer.IsBeaming = false;
        _watched = _saucer.Position;
        yield return Toast(viewer, 2.7f);

        yield return _saucer.FlyAlong(1.7f,
            [_saucer.Position, new(9, 9.5f, -6), new(26, 34, -120), new(44, 118, -440)], isLeaving: true);
        effects.IsSaucerHere = false;
        yield return Slide(0.16f, 0, 1, value => effects.Twinkle = value);
        yield return Slide(0.7f, 1, 0, value => effects.Twinkle = value);
        yield return Wait(1.2f);
        _watched = machine.Middle;                              // and it still hums
        yield return Wait(3.2f);
    }

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    static Beat After(float seconds, Beat beat) => dt => (seconds -= dt) <= 0 && beat(dt);

    Beat LookAround(float seconds, Vector3 at) => dt =>
    {
        _pilot.LookAt = at;
        return (seconds -= dt) <= 0;
    };

    /// <summary>The beam is also the lift. The feet hang down a little, as they do when nothing carries them.</summary>
    Beat RideTheBeam(SaucerEffects effects, float from, float to, float seconds)
    {
        _pilot.Spot = _pilot.Spot with { X = _saucer.Position.X, Z = _saucer.Position.Z };
        _saucer.BeamFoot = 0;
        _saucer.IsBeaming = true;
        _isAboard = false;
        var ride = Slide(seconds, from, to, value =>
        {
            _pilot.Spot = _pilot.Spot with { Y = value };
            _watched = _pilot.HeadPosition;
        });
        return Together(ride, effects.Glitter(seconds));
    }

    /// <summary>
    /// It looks for a witness. There is only one. A long look from black eyes would be a threat, but whoever blinks and
    /// then smiles a little has only been embarrassed.
    /// </summary>
    Beat TurnToTheViewer(Vector3 viewer, float seconds)
    {
        const float blinkAt = 0.8f;
        const float smileAt = 1.1f;
        float elapsed = 0;
        return dt =>
        {
            if (elapsed < blinkAt && elapsed + dt >= blinkAt) _pilot.Blink();
            elapsed += dt;
            _pilot.YawGoal = YawToward(viewer) - 0.35f;
            _pilot.LookAt = viewer;
            _pilot.SmileGoal = elapsed > smileAt && elapsed < seconds ? 1 : 0;
            return elapsed >= seconds;
        };
    }

    Beat ShakeIt(SaucerEffects effects, MachineInBeam machine, float seconds)
    {
        float elapsed = 0;
        var glitter = effects.Glitter(seconds);
        return dt =>
        {
            elapsed += dt;
            glitter(dt);
            float strength = Mathematics.SmoothStep(0, 0.15f, elapsed) * Mathematics.SmoothStep(seconds, seconds - 0.15f, elapsed);
            machine.Shake = 0.32f * strength * MathF.Sin(elapsed * MathF.Tau * 3);
            machine.Roll = MathF.PI + 0.10f * strength * MathF.Sin(elapsed * MathF.Tau * 1.5f);
            _saucer.Position = _saucer.Position with { Y = HoverHeight + 0.5f * machine.Shake };
            return elapsed >= seconds;
        };
    }

    Beat LiftTheCan(SaucerEffects effects, float seconds)
    {
        _can.PickUp();
        var from = _can.Position;
        var lift = Slide(seconds, 0, 1, share =>
        {
            _can.Position = Vector3.Lerp(from, _saucer.Position + new Vector3(0, 0.3f, 0), share);
            _can.Upright = MathF.Min(1, share * 3);
            _watched = _can.Position;
        });
        return Together(lift, effects.Glitter(seconds));
    }

    /// <summary>Your health.</summary>
    Beat Toast(Vector3 viewer, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            _pilot.YawGoal = YawToward(viewer);
            _pilot.LookAt = viewer;
            _pilot.SmileGoal = 1;
            _holdsCan = true;
            _raised = Mathematics.SmoothStep(0.2f, 0.9f, elapsed);
            _can.Upright = 1;
            _saucer.Position += new Vector3(0, -0.25f * dt * MathF.Cos(elapsed * 2), 0);
            return elapsed >= seconds;
        };
    }

    // ---- Details ------------------------------------------------------------------------------------------

    /// <summary>Beside the lit window of the machine, so that nobody loses sight of what this is about.</summary>
    static Vector3 StandingPlace(MachineInBeam machine) => machine.ToWorld(new Vector3(0.66f, 0, 1.02f)) with { Y = 0 };

    float YawToward(Vector3 point) => MathF.Atan2(point.X - _pilot.Spot.X, point.Z - _pilot.Spot.Z);

    public override void Update(float dt)
    {
        _script?.Play(dt);
        _saucer.Update(dt);
        if (_isAboard) _pilot.Spot = _saucer.Cockpit;
        else if (_pilot.Spot.Y <= 0) _watched = _pilot.HeadPosition;
        if (_isAboard && !_can.IsVisible && _machine is { Height: 0 }) _watched = _saucer.Position;
        // Its hand comes along with the saucer, and the can with its hand.
        if (_holdsCan) _pilot.Reach = _pilot.Spot + new Vector3(-0.42f, 1.00f + 0.50f * _raised, 0.40f);
        _pilot.Update(dt);
        if (_holdsCan) _can.Position = _pilot.RightHand + new Vector3(0, 0.10f, 0.04f);
        if (_stage is { } stage) _pilot.LeaveTracks(stage);
        _machine?.Update(dt);
        _can.Update(dt);
        _effects?.Update(dt);
    }

    bool IsSaucerHere => _effects is { IsSaucerHere: true };

    public override void Draw(Renderer renderer)
    {
        _effects?.Draw(renderer);
        if (!IsSaucerHere) return;
        _saucer.Draw(renderer);
        _pilot.Draw(renderer);
        _can.Draw(renderer);
        if (_coin <= 0) return;
        var coin = _pilot.RightHand + new Vector3(0, 0.07f, 0);
        renderer.DrawBall(Matrix4x4.CreateScale(0.085f * _coin, 0.085f * _coin, 0.03f)
            * Matrix4x4.CreateTranslation(coin),
            new Vector4(1.6f, 1.25f, 0.45f, 1));
    }

    public override void DrawTransparent(Renderer renderer)
    {
        if (IsSaucerHere) _saucer.DrawTransparent(renderer);
        _effects?.DrawTransparent(renderer);
    }

    public override void Dispose()
    {
        _saucer.Dispose();
        _pilot.Dispose();
        _effects?.Dispose();
    }
}
