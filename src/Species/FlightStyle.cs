namespace Birds3D.Species;

/// <summary>
/// Cloud: all around each other. Line: one behind the other, as pelicans and cranes do. Vee: two such lines behind one
/// leader, as geese do.
/// </summary>
public enum Formation { Cloud, Line, Vee }

/// <summary>How a bird moves.</summary>
public sealed record FlightStyle
{
    /// <summary>Meters per second on screen.</summary>
    public float Speed { get; init; } = 6.5f;
    public float WingbeatsPerSecond { get; init; } = 7f;

    /// <summary>How far the wings go up and down from level, in radians.</summary>
    public float FlapAngle { get; init; } = 0.95f;

    /// <summary>
    /// The bounce of small birds, which close their wings between bursts of flapping. 0 none, 1 strong.
    /// </summary>
    public float Bounding { get; init; }

    /// <summary>Share of the time spent gliding, 0..1.</summary>
    public float Gliding { get; init; }

    /// <summary>
    /// How far the arm is raised and the hand lowered while it glides, in radians. 0 is as flat as a board; gulls have
    /// a clear bend at the wrist.
    /// </summary>
    public float GlideArch { get; init; }

    public Formation Formation { get; init; } = Formation.Cloud;

    /// <summary>Meters between neighbors in the air.</summary>
    public float Spacing { get; init; } = 1.3f;

    /// <summary>
    /// For birds that stay together for life: in the air each keeps close to its own partner, and the pairs keep apart.
    /// Only in a Cloud.
    /// </summary>
    public bool InPairs { get; init; }

    /// <summary>The share of landings on open ground that end in a somersault, 0..1.</summary>
    public float Clumsiness { get; init; }

    /// <summary>How much it fidgets while resting; 1 is average.</summary>
    public float Restlessness { get; init; } = 1f;

    /// <summary>
    /// How fast it strolls about on the ground, in meters per second. 0 for birds that hop, like most small ones.
    /// </summary>
    public float WalkingSpeed { get; init; }

    /// <summary>
    /// How fast it paddles about on the water, in meters per second; 0 for birds that cannot swim. It needs perches
    /// that are <see cref="Flocking.Perch.IsAfloat"/>, and comes down on them on its heels.
    /// See <see cref="Flocking.Swimming"/>.
    /// </summary>
    public float SwimmingSpeed { get; init; }

    /// <summary>
    /// How far it rolls from side to side as it walks, in degrees. A bird with short legs far apart has to put its
    /// whole weight over one foot before it can lift the other. It then keeps its head still instead of nodding.
    /// </summary>
    public float Waddle { get; init; }

    /// <summary>The share of its time that it rests on one leg, 0..1.</summary>
    public float OnOneLeg { get; init; }

    /// <summary>
    /// Now and then a number of them gather and march up and down in step, flicking their heads left and right. It
    /// needs a <see cref="Engine.Stage.ParadeGrounds"/>.
    /// </summary>
    public bool Marches { get; init; }

    /// <summary>
    /// On a branch or a rail (a <see cref="Flocking.PerchRow"/>) they shuffle together until they sit in one tight row,
    /// and then quarrel about the warm places in the middle.
    /// </summary>
    public bool Huddles { get; init; }

    /// <summary>
    /// Now and then one of them chases another off a <see cref="Flocking.Perch.IsPrized"/> perch and takes its place.
    /// </summary>
    public bool StealsSeats { get; init; }

    /// <summary>
    /// The third pose (see <see cref="Shape.HeadFeeding"/>) is not a meal but a call: the head thrown back and the bill
    /// in the air.
    /// </summary>
    public bool CallsOut { get; init; }
}
