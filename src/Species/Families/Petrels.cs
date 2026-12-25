using System.Numerics;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>
/// Petrels live on the open sea and come ashore only to breed. Their legs are good for paddling and not for much else,
/// so on land they sit. In the air they hold their long wings stiff and let the wind do the work.
/// </summary>
public static class Petrels
{
    static readonly Vector3 PureWhite = Hex(0xF6F8FA);
    static readonly Vector3 Soot = Hex(0x1F1C1E);

    /// <summary>White all over, with eyes and a bill like three pieces of coal. No bird breeds further
    /// south.</summary>
    public static readonly BirdSpecies SnowPetrel = new()
    {
        Name = "Snow petrel",
        Latin = "Pagodroma nivea",
        Scale = 0.80f,
        RealLength = 0.33f,
        Shape = new()
        {
            HalfWidth = 0.245f,
            HalfHeight = 0.245f,
            Pitch = 10,
            HeadRadius = 0.170f,
            HeadFlying = new(0.055f, 0.53f),
            HeadPerched = new(0.300f, 0.385f),
            HeadTilt = 8,
            EyeSize = 0.15f,
            EyeForward = 0.48f,
            BillLength = 0.135f,
            BillRadius = 0.036f,
            BillDepth = 1.15f,
            BillHook = 0.42f,
            BillTaper = 2.0f,
            TailLength = 0.33f,
            TailHalfWidth = 0.17f,
            TailFork = -0.03f,
            TailLift = 9,
            LegLength = 0.285f,
            LegRadius = 0.017f,
            ToeLength = 0.13f,
            AnkleBack = 0.10f,
            HasWebbedFeet = true,
            WingLength = 1.36f,
            WingFront = [0.13f, 0.20f, 0.27f, 0.29f, 0.20f, 0.05f, -0.12f, -0.30f],
            WingRear = [-0.19f, -0.17f, -0.12f, -0.08f, -0.10f, -0.17f, -0.27f, -0.36f],
            WingFingers = 0.04f,
            FoldedWingTip = -0.86f,
            FoldedCover = 0.62f,
        },
        Flight = new()
        {
            Speed = 8.4f,
            WingbeatsPerSecond = 3.6f,
            FlapAngle = 0.58f,
            Gliding = 0.55f,
            GlideArch = 0.10f,
            Spacing = 2.1f,
            Restlessness = 0.7f,
        },
        Plumage = new()
        {
            Body = (_, _) => PureWhite,
            Head = _ => PureWhite,
            Wing = (span, chord) => chord > 0.7f && span > 0.2f ? Hex(0xE4EAF0) : PureWhite,
            Underwing = (_, chord) => chord > 0.5f ? Hex(0xD6DFE8) : PureWhite,
            Tail = (_, _) => PureWhite,
            Bill = Hex(0x15161A),
            Legs = Hex(0x4A5560),
            Eye = Hex(0x08080A),
            EyeRing = Hex(0x2A2C32),
        },
    };

    /// <summary>
    /// Sailors call it pintado, the painted one: a black head and a back like a chessboard that somebody dropped.
    /// </summary>
    public static readonly BirdSpecies CapePetrel = SnowPetrel with
    {
        Name = "Cape petrel",
        Latin = "Daption capense",
        Scale = 0.84f,
        RealLength = 0.39f,
        Shape = SnowPetrel.Shape with { HalfWidth = 0.260f, HeadRadius = 0.175f, WingLength = 1.32f },
        Flight = SnowPetrel.Flight with { WingbeatsPerSecond = 3.9f },
        Plumage = SnowPetrel.Plumage with
        {
            Body = (along, up) =>
                along < 0.16f ? Soot
                : up < 0.10f ? White
                : IsCheckered(along * 5.5f, up * 2.6f) ? Soot : White,
            Head = direction => direction.Y < -0.65f && direction.Z > -0.2f ? Hex(0x4A4446) : Soot,
            // Two white windows in a dark wing: one in the arm, one in the hand.
            Wing = (span, chord) =>
                span is > 0.10f and < 0.46f && chord > 0.34f ? (IsCheckered(span * 14, chord * 4) ? Soot : White)
                : span is > 0.56f and < 0.86f && chord is > 0.30f and < 0.86f ? White
                : Soot,
            Underwing = (span, chord) => chord < 0.20f || chord > 0.86f || span > 0.92f ? Soot : White,
            Tail = (_, along) => along > 0.62f ? Soot : White,
            Legs = Hex(0x2C2A2E),
            EyeRing = null,
        },
    };

    static bool IsCheckered(float column, float row) =>
        ((int)MathF.Floor(column) + (int)MathF.Floor(row)) % 2 == 0;
}
