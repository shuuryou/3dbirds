using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>Parrots: the large ones of the rainforest, and the small ones of South London.</summary>
public static class Parrots
{
    static readonly Shape MacawShape = new()
    {
        HalfWidth = 0.20f,
        HalfHeight = 0.215f,
        Pitch = 54,
        HeadRadius = 0.185f,
        HeadFlying = new(0.08f, 0.50f),
        EyeForward = 0.34f,
        EyeSize = 0.13f,
        // A nutcracker: as deep as the head, and it points straight down.
        BillLength = 0.19f,
        BillRadius = 0.088f,
        BillDepth = 1.55f,
        BillHook = 1.0f,
        TailLength = 1.50f,
        TailHalfWidth = 0.115f,
        TailFork = -0.95f,
        TailLift = -10,
        TailHangs = true,
        LegLength = 0.43f,
        LegRadius = 0.028f,
        ToeLength = 0.12f,
        Print = PrintShape.Parrot,
        WingLength = 1.22f,
        WingFront = [0.17f, 0.25f, 0.24f, 0.12f, -0.12f],
        WingRear = [-0.29f, -0.31f, -0.29f, -0.27f, -0.27f],
        WingFingers = 0.40f,
        FoldedWingTip = -0.86f,
        FoldedCover = 0.66f,
    };

    static readonly FlightStyle MacawFlight = new()
    {
        Speed = 7.0f,
        WingbeatsPerSecond = 2.5f,
        FlapAngle = 0.72f,
        Gliding = 0.12f,
        Spacing = 2.5f,
        InPairs = true,
        Restlessness = 0.7f,
    };

    /// <summary>The bare skin around the eye, which blushes when a macaw is excited.</summary>
    static bool IsBareFace(Vector3 direction) =>
        MathF.Abs(direction.X) > 0.42f && direction.Z > 0.08f && direction.Y is > -0.62f and < 0.34f;

    public static readonly BirdSpecies ScarletMacaw = new()
    {
        Name = "Scarlet macaw",
        Latin = "Ara macao",
        Scale = 0.92f,
        RealLength = 0.85f,
        Shape = MacawShape,
        Flight = MacawFlight,
        Plumage = new()
        {
            Body = (along, up) => along > 0.74f && up > 0.1f ? Hex(0x4F9BC4) : Hex(0xC4201C),
            Head = direction => IsBareFace(direction) ? Hex(0xEFE3DA) : Hex(0xC4201C),
            Wing = (span, chord) =>
                span > 0.74f ? Hex(0x1D4C9C)
                : chord < 0.26f - 0.18f * span ? Hex(0xC4201C)
                : chord < 0.52f ? Hex(0xE9B21E)                         // the yellow band
                : chord < 0.60f ? Hex(0x4F8F3C)                         // with green tips
                : Hex(0x1D4C9C),
            Underwing = (_, chord) => chord < 0.35f ? Hex(0xC4301C) : Hex(0x9C2A1C),
            Tail = (side, along) => MathF.Abs(side) > 0.8f ? Hex(0x2A62A8) : Hex(0xC2241C),
            Bill = Hex(0xE6D8BE),
            BillTip = Hex(0x3A3230),
            LowerBill = Hex(0x1E1B1B),
            Legs = Hex(0x3A3634),
            EyeRing = Hex(0xE2D27A),
        },
    };

    public static readonly BirdSpecies BlueAndYellowMacaw = ScarletMacaw with
    {
        Name = "Blue-and-yellow macaw",
        Latin = "Ara ararauna",
        Plumage = new()
        {
            Body = (_, up) => up > 0.15f ? Hex(0x1C7FBE) : Hex(0xE8A51C),
            Head = direction =>
                direction.Y < -0.52f && direction.Z > -0.1f ? Hex(0x1D2320)     // a black strap under the chin
                : IsBareFace(direction) ? Hex(0xF1EDE4)
                : direction.Y > 0.30f && direction.Z > 0.30f ? Hex(0x5E9E48)    // a green forehead
                : direction.Y < 0.15f ? Hex(0xE8A51C)
                : Hex(0x1C7FBE),
            Wing = (span, chord) => chord > 0.55f || span > 0.74f ? Hex(0x1B4FA2) : Hex(0x1C84BE),
            Underwing = (_, _) => Hex(0xD6A022),
            Tail = (_, _) => Hex(0x1F68B0),
            Bill = Hex(0x262424),
            Legs = Hex(0x3A3634),
            EyeRing = Hex(0xE2D27A),
        },
    };

    // ---- Parakeets ----------------------------------------------------------------------------------------

    /// <summary>
    /// The necktie of the male, in directions from the middle of the head: a black chin that runs out into a stripe
    /// below the cheek, and behind the stripe a zone of rose. The crown stays green.
    /// </summary>
    static bool IsBlackRing(Vector3 direction) =>
        direction.Z is > -0.05f and < 0.55f && direction.Y < -0.68f
        || direction.Z is > -0.30f and <= -0.05f && direction.Y is > -0.80f and < -0.02f;

    static bool IsRoseRing(Vector3 direction) => direction.Z <= -0.30f && direction.Y is > -0.75f and < 0.16f;

    /// <summary>
    /// Bright green, at home in India, and since about 1970 also in the parks of London. Nobody knows for certain who
    /// left the cage open. They fly fast, straight and in a tight bunch, and all of them scream while they do it.
    /// </summary>
    public static readonly BirdSpecies RingNeckedParakeet = new()
    {
        Name = "Ring-necked parakeet",
        Latin = "Psittacula krameri",
        Scale = 0.66f,
        RealLength = 0.40f,
        Shape = MacawShape with
        {
            HalfWidth = 0.175f,
            HalfHeight = 0.185f,
            Pitch = 50,
            HeadRadius = 0.170f,
            HeadFlying = new(0.07f, 0.47f),
            BillLength = 0.12f,
            BillRadius = 0.072f,
            BillDepth = 1.45f,
            TailLength = 1.55f,
            TailHalfWidth = 0.085f,
            TailFork = -1.15f,
            LegLength = 0.41f,
            LegRadius = 0.022f,
            ToeLength = 0.10f,
            WingLength = 1.02f,
            // A narrow, swept-back wing: this bird is built for speed, not for gliding over the treetops.
            WingFront = [0.15f, 0.21f, 0.17f, 0.02f, -0.24f],
            WingRear = [-0.26f, -0.27f, -0.26f, -0.27f, -0.32f],
            WingFingers = 0.12f,
        },
        Flight = new()
        {
            Speed = 9.0f,
            WingbeatsPerSecond = 5.2f,
            FlapAngle = 0.80f,
            Gliding = 0.06f,
            Spacing = 1.35f,
            Restlessness = 1.3f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                along < 0.16f && up > 0.2f ? Hex(0x66A272)                      // a breath of blue on the nape
                : up > 0.1f ? Hex(0x55942C)
                : Hex(0x8DB04A),
            Head = direction =>
                IsBlackRing(direction) ? Hex(0x1C2018)
                : IsRoseRing(direction) ? Hex(0xDC7F7C)
                : Hex(0x6AA232),
            Wing = (span, chord) => span > 0.55f || chord > 0.70f ? Hex(0x3A7629) : Hex(0x59982E),
            Underwing = (_, chord) => chord < 0.36f ? Hex(0xA6C64A) : Hex(0x6E7A66),
            Tail = (side, _) => MathF.Abs(side) < 0.5f ? Hex(0x3C7F88) : Hex(0x8FAE40),
            Bill = Hex(0xCF2E28),
            LowerBill = Hex(0x6E2220),
            Legs = Hex(0x8A8478),
            EyeRing = Hex(0xE2A05A),
        },
    };

    /// <summary>The same, without the necktie.</summary>
    public static readonly BirdSpecies RingNeckedParakeetHen = RingNeckedParakeet with
    {
        Name = "Ring-necked parakeet (female)",
        Shape = RingNeckedParakeet.Shape with { TailLength = 1.35f },
        Plumage = RingNeckedParakeet.Plumage with
        {
            Head = direction => direction.Z < -0.42f && direction.Y < 0.12f ? Hex(0x62A056) : Hex(0x6AA232),
        },
    };
}
