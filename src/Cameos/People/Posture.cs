using System.Numerics;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.People;

/// <summary>
/// How a person holds themselves at one moment. Coordinates of the person: meters for somebody of 1.55 m, who stands on
/// the origin and faces +Z, with the left hand at +X.
/// </summary>
public readonly record struct Posture
{
    /// <summary>Whoever bends down, bends here.</summary>
    static readonly Vector3 Hips = new(0, 0.62f, 0);

    static readonly Vector3 Neck = new(0, 1.13f, 0.01f);
    static readonly Vector3 LeftShoulder = new(0.150f, 1.005f, 0);

    /// <summary>Radians forward.</summary>
    public float Lean { get; init; }

    /// <summary>How far the knees have given way, in meters. One only sees it from the coat coming down.</summary>
    public float Squat { get; init; }

    /// <summary>Radians to the side: with every step the weight goes over the other foot.</summary>
    public float Waddle { get; init; }

    // The middle of each sole, and of each hand.
    public Vector3 LeftFoot { get; init; }
    public Vector3 RightFoot { get; init; }
    public Vector3 LeftHand { get; init; }
    public Vector3 RightHand { get; init; }

    /// <summary>Which hand carries the bag: 1 is the left, -1 the right, 0 leaves it at home.</summary>
    public int BagSide { get; init; }

    /// <summary>Radians; the bag is a pendulum.</summary>
    public float BagSwing { get; init; }

    // The head, in radians. Positive is to the left, down, and toward the left shoulder.
    public float HeadYaw { get; init; }
    public float HeadPitch { get; init; }
    public float HeadRoll { get; init; }

    public Vector3 Hand(int side) => side > 0 ? LeftHand : RightHand;

    public Vector3 Foot(int side) => side > 0 ? LeftFoot : RightFoot;

    /// <summary>Everything above the shoes tips over the point between them.</summary>
    public Matrix4x4 Sway => Matrix4x4.CreateRotationZ(-Waddle) * Matrix4x4.CreateTranslation(Waddle * 0.35f, 0, 0);

    /// <summary>Where the upper body goes when she leans. It is stiff, so one matrix does it.</summary>
    public Matrix4x4 Chest => AroundHips(Lean);

    /// <summary>
    /// For the coat, which is not stiff. A coat that turned as a whole would lift its hem at the back like a bell. So
    /// each point turns by an angle of its own: not at all near the knees, and all the way at the shoulders.
    /// </summary>
    public Vector3 Bend(Vector3 onCoat) =>
        Vector3.Transform(onCoat, AroundHips(Lean * SmoothStep(0.38f, 1.0f, onCoat.Y)));

    /// <summary>From the head, which is built around its own middle, to the person.</summary>
    public Matrix4x4 Head(Vector3 middleOfHead) =>
        Matrix4x4.CreateTranslation(middleOfHead - Neck)
        * Matrix4x4.CreateRotationZ(-HeadRoll)
        * Matrix4x4.CreateRotationX(HeadPitch)
        * Matrix4x4.CreateRotationY(HeadYaw)
        * Matrix4x4.CreateTranslation(Neck)
        * Chest
        * Sway;

    public Vector3 Shoulder(int side) => Vector3.Transform(LeftShoulder * new Vector3(side, 1, 1), Chest);

    /// <summary>
    /// Matrices always turn around the origin, so first move the hips there, then turn, then move them back.
    /// </summary>
    Matrix4x4 AroundHips(float angle) =>
        Matrix4x4.CreateTranslation(-Hips)
        * Matrix4x4.CreateRotationX(angle)
        * Matrix4x4.CreateTranslation(Hips - new Vector3(0, Squat, 0));
}
