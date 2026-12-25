using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Species;

/// <summary>
/// The build of a bird, in body lengths. Positions are given as (up, forward) from the center of the body. Whatever
/// a species does not mention keeps the value below, which suits an average songbird.
/// </summary>
public sealed record Shape
{
    // ---- Body ---------------------------------------------------------------------------------------------
    public float HalfWidth { get; init; } = 0.25f;
    public float HalfHeight { get; init; } = 0.26f;

    /// <summary>How upright it perches, in degrees: 0 is level (a gull), 60 is a post (an owl).</summary>
    public float Pitch { get; init; } = 30f;

    // ---- Head ---------------------------------------------------------------------------------------------
    public float HeadRadius { get; init; } = 0.21f;
    public Vector2 HeadFlying { get; init; } = new(0.17f, 0.50f);

    /// <summary>Where the head is when standing; worked out from the flying position if left empty.</summary>
    public Vector2? HeadPerched { get; init; }

    /// <summary>How far the bill points down when standing, in degrees.</summary>
    public float HeadTilt { get; init; }

    /// <summary>0 for a head that runs out toward the bill, 1 for one that ends in a flat dish, as an owl's does.
    /// </summary>
    public float FaceFlatness { get; init; }

    /// <summary>In head radii: 0 is at the side of the head, 0.8 looks forward. In a flat face it takes 1.2.</summary>
    public float EyeForward { get; init; } = 0.42f;

    /// <summary>In head radii.</summary>
    public float EyeSize { get; init; } = 0.16f;

    /// <summary>How wide the colored edge around the eye is, in eye radii: 1.35 is a thin rim, 2 a pair of glasses.
    /// </summary>
    public float EyeRingSize { get; init; } = 1.35f;

    /// <summary>Length of the feathers that stand up on the crown; 0 for none.</summary>
    public float CrestLength { get; init; }

    /// <summary>How far the crest is swept back, in degrees: 0 stands up, 45 is combed.</summary>
    public float CrestSweep { get; init; }

    /// <summary>0 puts the crest on the middle of the crown (a lapwing), 1 splits it into two ears (an owl).</summary>
    public float CrestSplit { get; init; }

    /// <summary>
    /// A single plume that rises from the forehead and nods forward, thicker toward its end: the comma of a quail. Its
    /// length, or 0 for none.
    /// </summary>
    public float Topknot { get; init; }

    // ---- Bill ---------------------------------------------------------------------------------------------
    public float BillLength { get; init; } = 0.16f;

    /// <summary>Half the width at the root.</summary>
    public float BillRadius { get; init; } = 0.045f;

    /// <summary>Height as a share of the width: 0.5 is a duck, 1 a tit, 1.5 a parrot.</summary>
    public float BillDepth { get; init; } = 0.85f;

    /// <summary>How far the tip bends down, as a share of the length: 0.1 is a gull, 0.7 a parrot.</summary>
    public float BillHook { get; init; } = 0.06f;

    /// <summary>
    /// How long it stays thick before it comes to a point: 1.4 is a cone, 2.5 is round as a puffin's.
    /// </summary>
    public float BillTaper { get; init; } = 1.4f;

    /// <summary>How many small fish it carries home, crosswise in the bill, heads and tails hanging out.</summary>
    public int FishInBill { get; init; }

    /// <summary>The bag under a pelican's bill.</summary>
    public bool HasPouch { get; init; }

    // ---- Neck, for birds that have a visible one ----------------------------------------------------------
    /// <summary>0 for no neck: the head then sits on the shoulders and flows into the body.</summary>
    public float NeckRadius { get; init; }

    /// <summary>Points the neck passes through between body and head, in either pose.</summary>
    public Vector2[] NeckFlying { get; init; } = [];
    public Vector2[] NeckPerched { get; init; } = [];

    // ---- Feeding, for birds that hold their head upside down in the water ---------------------------------
    /// <summary>
    /// Where the head is then. Without it a bird simply bows down to pick at something. The same third pose serves
    /// birds that throw their head back to call, see <see cref="FlightStyle.CallsOut"/>.
    /// </summary>
    public Vector2? HeadFeeding { get; init; }
    public Vector2[] NeckFeeding { get; init; } = [];

    /// <summary>As <see cref="HeadTilt"/>: 90 points the bill straight down, 180 is completely upside down,
    /// and below zero it points up.</summary>
    public float FeedingTilt { get; init; }

    // ---- Tail ---------------------------------------------------------------------------------------------
    public float TailLength { get; init; } = 0.45f;

    /// <summary>Half the width at the end, in flight. It is folded when perched.</summary>
    public float TailHalfWidth { get; init; } = 0.13f;

    /// <summary>
    /// How much shorter the middle feathers are than the outer ones: 0.03 is a finch, 0.6 a swallow. Below zero the
    /// middle ones are the longest, as on a magpie.
    /// </summary>
    public float TailFork { get; init; } = 0.03f;

    /// <summary>How far a perched bird raises its tail out of line with the back, in degrees.</summary>
    public float TailLift { get; init; }

    /// <summary>
    /// True for a tail that hangs down past the feet, as on a macaw. Such a bird needs perches with air behind them: a
    /// branch, or a ledge that it faces (see Perch.Facing). On flat ground its tail would go through the floor.
    /// </summary>
    public bool TailHangs { get; init; }

    /// <summary>Plumes that droop over the tail when standing, as on a crane.</summary>
    public bool HasBustle { get; init; }

    // ---- Legs ---------------------------------------------------------------------------------------------
    /// <summary>From the center of the body to the ground.</summary>
    public float LegLength { get; init; } = 0.42f;

    /// <summary>0 for a bird without legs.</summary>
    public float LegRadius { get; init; } = 0.016f;
    public float ToeLength { get; init; } = 0.13f;

    /// <summary>How far the ankle sticks out behind, as a share of the length of the leg: 0 is a post.</summary>
    public float AnkleBack { get; init; } = 0.22f;

    /// <summary>Skin between the toes: ducks, gulls, pelicans, flamingos.</summary>
    public bool HasWebbedFeet { get; init; }

    /// <summary>
    /// What its foot leaves in the snow. Without this it is webbed for whoever has webbed feet, and a songbird's for
    /// all others.
    /// </summary>
    public PrintShape? Print { get; init; }

    public PrintShape FootPrint => Print ?? (HasWebbedFeet ? PrintShape.Webbed : PrintShape.Songbird);

    /// <summary>
    /// For birds that swim: how high the center of the body is above the water. A duck is a cork, a cormorant half a
    /// submarine.
    /// </summary>
    public float FloatHeight { get; init; } = 0.10f;

    /// <summary>Stretched out behind in flight instead of tucked in.</summary>
    public bool LegsTrail { get; init; }

    // ---- Wings --------------------------------------------------------------------------------------------
    /// <summary>One wing, from shoulder to tip. 0 for a bird without wings.</summary>
    public float WingLength { get; init; } = 0.95f;

    /// <summary>
    /// The front edge of the spread wing: how far forward it lies, at even steps from root to tip. Together with
    /// <see cref="WingRear"/> it draws the outline: far apart at the tip is a broad, round wing (a tit, a crow), close
    /// together and swept back is a pointed one (a swallow, a gull).
    /// </summary>
    public float[] WingFront { get; init; } = [0.18f, 0.24f, 0.23f, 0.14f, -0.06f];

    /// <summary>The rear edge, in the same way.</summary>
    public float[] WingRear { get; init; } = [-0.26f, -0.29f, -0.30f, -0.30f, -0.22f];

    /// <summary>Gaps between the feathers at the tip: 0 is closed (a swallow), 1 are long fingers (a crane).</summary>
    public float WingFingers { get; init; } = 0.35f;

    /// <summary>How far back the tip of the closed wing lies.</summary>
    public float FoldedWingTip { get; init; } = -0.62f;

    /// <summary>
    /// How much of the closed wing is hidden by the small feathers on top, which take their color from the front
    /// half of the wing. Near 1 only the tips of the flight feathers show.
    /// </summary>
    public float FoldedCover { get; init; } = 0.48f;

    // ---- From flying to perched ---------------------------------------------------------------------------

    /// <summary>A point on the level, flying bird, and where it goes when the bird sits up.</summary>
    public PosedPoint Pose(Vector3 flying) => new(SitUp(flying), flying);

    /// <summary>Turns a point about the sideways axis, by the angle at which this bird perches.</summary>
    public Vector3 SitUp(Vector3 flying) => NoseUp(flying, Pitch);

    /// <summary>Turns a point about the sideways axis, so that whatever lies in front goes up.</summary>
    public static Vector3 NoseUp(Vector3 point, float degrees)
    {
        float angle = degrees * MathF.PI / 180f;
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        return new Vector3(point.X, point.Y * cos + point.Z * sin, point.Z * cos - point.Y * sin);
    }
}
