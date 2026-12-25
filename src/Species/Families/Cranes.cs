using Birds3D.Engine;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>Cranes, long at both ends.</summary>
public static class Cranes
{
    public static readonly BirdSpecies RedCrownedCrane = new()
    {
        Name = "Red-crowned crane (tancho)",
        Latin = "Grus japonensis",
        Scale = 0.95f,
        RealLength = 1.45f,
        Shape = new()
        {
            HalfWidth = 0.22f,
            HalfHeight = 0.24f,
            Pitch = 12,
            HeadRadius = 0.082f,
            HeadFlying = new(0.10f, 1.32f),
            HeadPerched = new(1.10f, 0.50f),
            HeadTilt = 6,
            EyeForward = 0.70f,
            EyeSize = 0.19f,
            EyeRingSize = 1.30f,
            BillLength = 0.26f,
            BillRadius = 0.026f,
            BillHook = 0,
            NeckRadius = 0.048f,
            NeckFlying = [new(0.05f, 0.65f), new(0.08f, 1.00f)],
            NeckPerched = [new(0.30f, 0.50f), new(0.60f, 0.53f), new(0.88f, 0.43f)],
            TailLength = 0.32f,
            TailHalfWidth = 0.14f,
            HasBustle = true,
            LegLength = 1.12f,
            LegRadius = 0.019f,
            ToeLength = 0.17f,
            Print = PrintShape.Crane,
            LegsTrail = true,
            WingLength = 1.50f,
            WingFront = [0.16f, 0.24f, 0.25f, 0.20f, 0.08f],
            WingRear = [-0.36f, -0.36f, -0.32f, -0.26f, -0.12f],
            WingFingers = 1,
            FoldedWingTip = -0.58f,
            FoldedCover = 1f,
        },
        Flight = new()
        {
            Speed = 6.8f,
            WingbeatsPerSecond = 1.5f,
            FlapAngle = 0.60f,
            Gliding = 0.2f,
            Formation = Formation.Line,
            Spacing = 2.8f,
            Restlessness = 0.4f,
        },
        Plumage = new()
        {
            Body = (_, _) => White,
            Head = direction =>
                direction.Y > 0.55f ? Hex(0xCB2A2A)                     // the red crown
                : direction.Z < 0.35f && direction.Y > -0.5f ? White    // from the eye backward
                : Black,
            Neck = (along, up) =>
                along < 0.34f ? White
                : along > 0.70f && up > 0.1f ? White                    // a white nape
                : Black,
            Wing = (span, chord) => span < 0.55f && chord > 0.60f ? Black : White,
            Tail = (_, along) => along > 1 ? Black : White,             // only the bustle is black
            // The real eye is dark brown on black. Without a pale rim nobody would find the face from the front.
            EyeRing = Hex(0xF2E6D2),
            Bill = Hex(0x8C8A66),
            Legs = Hex(0x2B2A2C),
        },
    };
}
