using System.Numerics;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The warthog has been practicing since the soda lake. On snow, without flamingos to copy from, and it does not fall.
/// </summary>
sealed class WarthogOnOneLeg : AnimalGuest
{
    const float Size = 1.0f;                // meters per animal unit

    readonly Warthog _warthog;
    readonly Vector3 _from;
    readonly Vector3 _corner;
    readonly Vector3 _stage;

    public WarthogOnOneLeg(Occasion occasion, Vector3 from, Vector3 corner, Vector3 stage)
        : this(new Warthog(), occasion, from, corner, stage) { }

    WarthogOnOneLeg(Warthog warthog, Occasion occasion, Vector3 from, Vector3 corner, Vector3 stage)
        : base(warthog, Size, occasion) => (_warthog, _from, _corner, _stage) = (warthog, from, corner, stage);

    protected override IEnumerator<Beat> Play()
    {
        Spot = _from;
        yield return Beats.Wait(4);
        FaceAlong(_corner - _from);
        yield return Go(_corner, speed: 3.0f, WarthogPose.Trot);
        Direction = Vector3.Normalize(_stage - _corner);
        yield return Go(_stage, speed: 2.5f, WarthogPose.Trot);

        // Sideways to the audience, as it should be.
        Direction = Vector3.UnitX;
        YawGoal = YawOf(new Vector3(1, 0, 0.35f));
        OwnBusiness = Viewer;
        yield return Stay(1.5f, WarthogPose.Attention);
        OwnBusiness = null;
        yield return Stay(1.0f, WarthogPose.CountLegs);         // four. As expected
        yield return Balance();
    }

    /// <summary>Up, and then for ever.</summary>
    Beat Balance()
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            TakePose(WarthogPose.OnOneLeg, rate: 4);
            _warthog.StandOnFarLeg(NearSide, share: Engine.Mathematics.SmoothStep(0.45f, 1.2f, elapsed));
            float firstDoubts = 0.09f * MathF.Exp(-0.5f * elapsed) * MathF.Sin(elapsed * 5.5f);
            Roll = 0.035f * MathF.Sin(elapsed * 1.7f) + firstDoubts;
            return false;
        };
    }

    protected override void Fidget(float dt) => Animal.TailSwing = 0.04f * MathF.Sin(Time * 5);
}
