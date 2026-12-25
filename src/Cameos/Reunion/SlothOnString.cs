using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Cameos.Beats;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The sloth set out first, and it is still on its way. It hangs from the string of bulbs that leads to the top of the
/// tree. All the others run, dive, ride and fly past below it. It gets there last, and exactly in time.
/// </summary>
sealed class SlothOnString(Occasion occasion, StringOfBulbs cable) : Guest(occasion)
{
    const float StepLength = 0.49f;         // meters, for a sloth of the usual size
    const float StepSeconds = 1.75f;
    const int Rounds = 5;                   // of four steps each
    const float LookAhead = MathF.PI / 2;   // radians, see Sloth.HeadYaw

    Sloth _sloth = new(Sloth.UsualSize);
    bool _isItsTurn;

    public override bool IsAlwaysThere => true;
    public override Vector3 Position => _sloth.Head;

    /// <summary>The moment that everybody has been waiting for without knowing it.</summary>
    public bool HasTouchedStar { get; private set; }

    public override void Start(Stage stage, Random rng)
    {
        _sloth = Sloth.For(stage);
        // The hand on our side ends up at the very end of the string, so everything is counted back from there.
        const float hand = Rounds * StepLength + 0.08f;
        _sloth.Curl = 0.12f;
        _sloth.HeadYaw = LookAhead * 0.75f;
        _sloth.EyesOpen = 0.55f;
        _sloth.NearHand.Grip = BeforeEnd(hand);
        _sloth.FarHand.Grip = BeforeEnd(hand + 0.19f);
        _sloth.NearFoot.Grip = BeforeEnd(hand + 0.70f);
        _sloth.FarFoot.Grip = BeforeEnd(hand + 0.86f);
        _sloth.Update(0);
    }

    /// <param name="meters">For a sloth of the usual size; a smaller one has less far to go.</param>
    Vector3 BeforeEnd(float meters) => cable.PointAt(1 - meters * _sloth.Shrinkage / cable.Length);

    float MetersLeft(Vector3 place) => (1 - (place.X - cable.PointAt(0).X) / (cable.PointAt(1).X - cable.PointAt(0).X))
        * cable.Length / _sloth.Shrinkage;

    public override void Enter(Flock flock) => _isItsTurn = true;

    protected override IEnumerator<Beat> Play()
    {
        yield return _ => _isItsTurn;
        yield return Slide(1.2f, _sloth.EyesOpen, 1, value => _sloth.EyesOpen = value);
        for (int round = 0; round < Rounds; round++)
        {
            yield return Reach(_sloth.NearHand);
            yield return Reach(_sloth.FarFoot);
            yield return Reach(_sloth.FarHand);
            yield return Reach(_sloth.NearFoot);
        }

        yield return _ => Occasion.IsEverybodyLooking;
        // They all look up. It looks back at them, and then it does what it came for.
        yield return Slide(2.0f, _sloth.HeadYaw, 0.25f, value => _sloth.HeadYaw = value);
        yield return Wait(0.5f);
        _sloth.NearHand.Hand = Occasion.Star.Position + new Vector3(-0.10f, -0.42f, 0.24f);
        yield return Together(
            Slide(3.6f, 0, 1, value => _sloth.NearHand.Free = value),
            Slide(3.6f, _sloth.Curl, 0.62f, value => _sloth.Curl = value),
            Slide(3.6f, 0, -0.35f, value => _sloth.HeadPitch = value));
        HasTouchedStar = true;
        yield return Wait(0.7f);
        yield return Slide(2.4f, 0, 1, value => _sloth.Smile = value);
        yield return Slide(2.5f, -0.35f, 0.12f, value => _sloth.HeadPitch = value);
    }

    /// <summary>One paw lets go, moves ahead below the string, and hooks on again.</summary>
    Beat Reach(Sloth.Paw paw)
    {
        float elapsed = 0;
        var from = paw.Grip;
        var to = BeforeEnd(MetersLeft(from) - StepLength);
        return dt =>
        {
            elapsed += dt;
            float progress = Mathematics.SmoothStep(0, StepSeconds, elapsed);
            paw.Grip = Vector3.Lerp(from, to, progress);
            paw.Hand = paw.Grip + _sloth.OpenHand;
            paw.Free = MathF.Sin(progress * MathF.PI);
            return elapsed >= StepSeconds;
        };
    }

    protected override void Live(float dt) => _sloth.Update(dt);

    public override void Draw(Renderer renderer) => _sloth.Draw(renderer);

    public override void Dispose() => _sloth.Dispose();
}
