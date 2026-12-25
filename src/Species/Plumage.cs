using System.Numerics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Species;

/// <summary>
/// Colors as rules rather than as a picture: for many points on the bird, a function is asked which color belongs
/// there. Write hard borders (if this then black, else white); they are softened on the way to the mesh. A stripe
/// narrower than about 0.15 falls between the points and turns into a blur. On screen colors come out brighter and
/// more saturated than they look here, so pick duller ones than in a photo.
/// </summary>
public sealed record Plumage
{
    // Nothing on a bird is pure white or pure black.
    public static readonly Vector3 White = Hex(0xF7F5F0);
    public static readonly Vector3 Black = Hex(0x17161A);

    /// <summary>(along, up): along runs from 0 at the chest to 1 at the tail, up from -1 (belly) to 1 (back).</summary>
    public required Func<float, float, Vector3> Body { get; init; }

    /// <summary>Gets the direction seen from the center of the head: +Y is the crown, +Z the bill.</summary>
    public required Func<Vector3, Vector3> Head { get; init; }

    /// <summary>
    /// (span, chord): span runs from 0 at the shoulder to 1 at the tip, chord from 0 (front) to 1 (rear).
    /// </summary>
    public required Func<float, float, Vector3> Wing { get; init; }

    /// <summary>The underside of the wing, in the same way. Without a rule it is like the top.</summary>
    public Func<float, float, Vector3>? Underwing { get; init; }

    /// <summary>
    /// (side, along): side is -1 or 1 on the outer feathers, along runs from 0 at the body to 1 at the end.
    /// The plumes of a bustle ask with along = 1.5.
    /// </summary>
    public required Func<float, float, Vector3> Tail { get; init; }

    /// <summary>
    /// For long necks, (along, up): along from 0 at the body to 1 at the head, up from -1 (throat) to 1 (nape).
    /// Without a rule it takes the color of the chest.
    /// </summary>
    public Func<float, float, Vector3>? Neck { get; init; }

    public Vector3 Bill { get; init; } = Hex(0x222222);

    /// <summary>The last part of the bill, if it has another color.</summary>
    public Vector3? BillTip { get; init; }

    /// <summary>
    /// For a bill with stripes across: each color, and how far it goes, from 0 at the root to 1 at the tip. Replaces
    /// the other colors of the bill.
    /// </summary>
    public (float Until, Vector3 Color)[]? BillBands { get; init; }

    /// <summary>The lower half of the bill, if it has another color.</summary>
    public Vector3? LowerBill { get; init; }
    public Vector3 Pouch { get; init; } = Hex(0xE9A53A);
    public Vector3 Legs { get; init; } = Hex(0x3A2E2A);
    public Vector3 Eye { get; init; } = Hex(0x0A0A0A);

    /// <summary>A colored edge around the eye, or the iris of a bird with a clear black pupil.</summary>
    public Vector3? EyeRing { get; init; }
}
