using System.Numerics;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>Loons, or divers: submarines that come up now and then to laugh at us.</summary>
public static class Loons
{
    public static readonly BirdSpecies CommonLoon = new()
    {
        Name = "Common loon",
        Latin = "Gavia immer",
        Scale = 0.86f,
        RealLength = 0.80f,
        Shape = new()
        {
            HalfWidth = 0.235f,
            HalfHeight = 0.200f,
            Pitch = 3,
            HeadRadius = 0.115f,
            HeadFlying = new(0.00f, 0.86f),
            HeadPerched = new(0.45f, 0.52f),
            HeadTilt = 2,
            EyeSize = 0.13f,
            EyeForward = 0.50f,
            EyeRingSize = 1.25f,
            BillLength = 0.235f,
            BillRadius = 0.040f,
            BillDepth = 1.05f,
            BillHook = 0,
            NeckRadius = 0.088f,
            NeckFlying = [new(0.00f, 0.54f), new(0.00f, 0.70f)],
            NeckPerched = [new(0.10f, 0.50f), new(0.26f, 0.52f)],
            TailLength = 0.10f,
            TailHalfWidth = 0.09f,
            LegLength = 0.36f,
            LegRadius = 0.020f,
            ToeLength = 0.16f,
            HasWebbedFeet = true,
            LegsTrail = true,
            FloatHeight = 0.045f,
            WingLength = 0.92f,
            WingFront = [0.14f, 0.20f, 0.18f, 0.06f, -0.14f],
            WingRear = [-0.20f, -0.19f, -0.17f, -0.18f, -0.22f],
            WingFingers = 0.1f,
            FoldedWingTip = -0.58f,
            FoldedCover = 1f,
        },
        Flight = new()
        {
            Speed = 9,
            WingbeatsPerSecond = 4.4f,
            FlapAngle = 0.6f,
            Restlessness = 0.5f,
            SwimmingSpeed = 0.6f,
        },
        Plumage = new()
        {
            Body = (along, up) => up < -0.05f ? White : Checkers(along * 9, up * 4),
            Head = _ => Hex(0x15201E),
            // Two collars, the upper one hardly more than a line.
            Neck = (along, up) => along is > 0.10f and < 0.48f && up < 0.75f ? White : Hex(0x15201E),
            Wing = (span, chord) => span > 0.6f ? Black : Checkers(span * 11, chord * 5),
            Underwing = (_, _) => White,
            Tail = (_, _) => Black,
            Bill = Hex(0x1C1C1E),
            Legs = Hex(0x33363A),
            Eye = Hex(0x1A0404),
            EyeRing = Hex(0xC02018),
        },
    };

    /// <summary>The back of a loon is a chessboard, or as much of one as fits between the points of our mesh.
    /// </summary>
    static Vector3 Checkers(float x, float y) =>
        MathF.Sin(x * MathF.PI) * MathF.Sin(y * MathF.PI) > 0.45f ? Hex(0xD5D8D6) : Black;
}
