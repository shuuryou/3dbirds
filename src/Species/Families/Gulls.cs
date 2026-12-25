using System.Numerics;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>
/// Gulls, who own the harbor and everything in it. Their wings are long and narrow, and bent at the wrist: an arm for
/// lift, and a hand to steer with.
/// </summary>
public static class Gulls
{
    static readonly Vector3 Snow = Hex(0xF4F3EF);
    static readonly Vector3 Mantle = Hex(0x949CA6);

    /// <summary>The big one, with the look of somebody who has read the rules and found a mistake in them.</summary>
    public static readonly BirdSpecies YellowLeggedGull = new()
    {
        Name = "Yellow-legged gull",
        Latin = "Larus michahellis",
        Scale = 0.96f,
        RealLength = 0.58f,
        Shape = new()
        {
            HalfWidth = 0.235f,
            HalfHeight = 0.245f,
            Pitch = 16,
            HeadRadius = 0.150f,
            HeadFlying = new(0.055f, 0.56f),
            HeadPerched = new(0.375f, 0.375f),
            HeadTilt = 4,
            EyeSize = 0.15f,
            EyeForward = 0.40f,
            BillLength = 0.215f,
            BillRadius = 0.031f,
            BillDepth = 1.35f,
            BillHook = 0.16f,
            BillTaper = 2.2f,
            // Head up, bill to the sky, and then that laugh.
            HeadFeeding = new(0.47f, 0.40f),
            FeedingTilt = -52,
            TailLength = 0.29f,
            TailHalfWidth = 0.19f,
            TailFork = 0.01f,
            TailLift = 5,
            LegLength = 0.46f,
            LegRadius = 0.0155f,
            ToeLength = 0.17f,
            AnkleBack = 0.10f,
            HasWebbedFeet = true,
            WingLength = 1.42f,
            // The front edge runs forward to the wrist and then sweeps back to the tip.
            WingFront = [0.12f, 0.20f, 0.29f, 0.33f, 0.25f, 0.10f, -0.08f, -0.27f],
            WingRear = [-0.22f, -0.20f, -0.15f, -0.10f, -0.10f, -0.16f, -0.25f, -0.33f],
            WingFingers = 0.06f,
            FoldedWingTip = -0.92f,
            FoldedCover = 0.58f,
        },
        Flight = new()
        {
            Speed = 7.6f,
            WingbeatsPerSecond = 2.5f,
            FlapAngle = 0.62f,
            Gliding = 0.68f,
            GlideArch = 0.24f,
            Spacing = 2.6f,
            Restlessness = 0.8f,
            WalkingSpeed = 0.75f,
            CallsOut = true,
            StealsSeats = true,
        },
        Plumage = new()
        {
            Body = (along, up) => up > 0.30f && along is > 0.20f and < 0.80f ? Mantle : Snow,
            Head = _ => Snow,
            Neck = (_, _) => Snow,
            Wing = (span, chord) =>
                span > 0.965f ? Snow                                        // the white mirrors at the very tip
                : span > 0.70f ? Hex(0x1E1D21)
                : chord > 0.86f ? Snow
                : Mantle,
            Underwing = (span, chord) => span > 0.80f ? Hex(0x2C2B30) : chord > 0.55f ? Hex(0xD3D6DA) : Snow,
            Tail = (_, _) => Snow,
            Bill = Hex(0xEDB02E),
            LowerBill = Hex(0xE69A28),
            Legs = Hex(0xE9B32C),
            Eye = Hex(0x15120E),
            EyeRing = Hex(0xE8C24A),
        },
    };

    /// <summary>The small one, neat as a waiter. Its head is not black at all but chocolate brown.</summary>
    public static readonly BirdSpecies BlackHeadedGull = YellowLeggedGull with
    {
        Name = "Black-headed gull",
        Latin = "Chroicocephalus ridibundus",
        Scale = 0.72f,
        RealLength = 0.36f,
        Shape = YellowLeggedGull.Shape with
        {
            HalfWidth = 0.220f,
            HalfHeight = 0.230f,
            Pitch = 15,
            HeadRadius = 0.158f,
            HeadPerched = new(0.355f, 0.365f),
            BillLength = 0.175f,
            BillRadius = 0.024f,
            BillDepth = 1.0f,
            BillHook = 0.10f,
            BillTaper = 1.6f,
            WingFront = [0.10f, 0.18f, 0.26f, 0.29f, 0.19f, 0.02f, -0.18f, -0.40f],
            WingRear = [-0.20f, -0.18f, -0.13f, -0.09f, -0.12f, -0.21f, -0.32f, -0.44f],
            FoldedWingTip = -0.95f,
        },
        Flight = YellowLeggedGull.Flight with { WingbeatsPerSecond = 3.3f, Speed = 7.6f, Spacing = 2.1f },
        Plumage = YellowLeggedGull.Plumage with
        {
            Body = (along, up) => up > 0.30f && along is > 0.20f and < 0.80f ? Hex(0xA3AAB3) : Snow,
            // The hood hangs lower in front than at the back, as if it were a size too small.
            Head = direction => direction.Z > -0.12f - 0.45f * direction.Y ? Hex(0x3A2720) : Snow,
            // A white blaze along the front of the hand, and a thin black hem.
            Wing = (span, chord) =>
                span > 0.80f || span > 0.55f && chord > 0.72f ? Hex(0x222126)
                : span > 0.50f && chord < 0.42f ? White
                : Hex(0xA3AAB3),
            Underwing = (span, chord) => span > 0.60f && chord > 0.35f ? Hex(0x6E7076) : Hex(0xDADCDF),
            Bill = Hex(0x8E2622),
            LowerBill = Hex(0x7C201E),
            Legs = Hex(0xB8322A),
            Eye = Hex(0x0E0C0C),
            EyeRing = Hex(0xEDE8E2),
        },
    };
}
