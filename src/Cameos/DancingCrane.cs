using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Species;
using Birds3D.Species.Families;

namespace Birds3D.Cameos;

/// <summary>
/// A red-crowned crane that dances: it bows, it leaps with half-open wings, and it throws a twig in the air. Real ones
/// do all of that, at any age and in any season, and nobody has found out why. Perhaps because it is fun.
/// </summary>
public sealed class DancingCrane(Stage stage, Random rng) : SoloBird(stage, Cranes.RedCrownedCrane, rng)
{
    const float DeepestBow = 0.92f;         // of what a bird can do, before its bill goes into the snow

    float _wings;

    /// <summary>0 stands upright, 1 is a deep bow.</summary>
    public float Bow { get; set; }

    /// <summary>Meters above the ground, while leaping.</summary>
    public float Height { get; set; }

    /// <summary>1 spreads the wings, 0 folds them.</summary>
    public float WingsGoal { get; set; }

    public Vector3 BillTip => Bird.BillTip;

    public override void Update(float dt)
    {
        if (!IsHere) return;
        base.Update(dt);
        if (!IsSitting)
        {
            _wings = Bird.WingOpenness;
            return;
        }
        // The animator folds the wings of every bird that stands. This one stands only now and then.
        _wings = Mathematics.EaseToward(_wings, WingsGoal, rate: 8, dt);
        Bird.WingOpenness = _wings;
        // Held high and still, at the top of a wingbeat. From the side a level wing is only a line.
        Bird.FlapPower = 1.5f * _wings;
        Bird.FlapPhase = MathF.Tau / 4;
        Bird.Position = Bird.Seat + new Vector3(0, Height, 0);
        // Peck counts down from 1 to 0, and the bow is deepest halfway: a sine. The arcsine finds the way back.
        Bird.Peck = MathF.Asin(DeepestBow * Bow) / MathF.PI;
    }

    /// <summary>In mid-air the legs dangle, one a little ahead of the other.</summary>
    protected override Gait Gait
    {
        get
        {
            float air = MathF.Min(Height * 2, 1);
            return new Gait { LeftFoot = new Vector2(0.20f, 0.16f) * air, RightFoot = new Vector2(0.02f, 0.03f) * air };
        }
    }
}
