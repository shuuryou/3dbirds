using System.Numerics;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>Geese: a barge on the water, a cyclist's dream in the air, and an opinion about everything.</summary>
public static class Geese
{
    static readonly Vector3 Brown = Hex(0x5F5044);
    static readonly Vector3 DarkBrown = Hex(0x463C36);
    static readonly Vector3 PaleBreast = Hex(0xB9A78F);

    public static readonly BirdSpecies CanadaGoose = new()
    {
        Name = "Canada goose",
        Latin = "Branta canadensis",
        Scale = 0.92f,
        RealLength = 0.95f,
        Shape = new()
        {
            HalfWidth = 0.245f,
            HalfHeight = 0.245f,
            Pitch = 9,
            HeadRadius = 0.106f,
            HeadFlying = new(0.08f, 0.98f),
            HeadPerched = new(0.78f, 0.50f),
            HeadTilt = 6,
            EyeSize = 0.15f,
            BillLength = 0.135f,
            BillRadius = 0.046f,
            BillDepth = 0.85f,
            BillHook = 0.03f,
            BillTaper = 1.9f,
            NeckRadius = 0.062f,
            NeckFlying = [new(0.02f, 0.56f), new(0.05f, 0.78f)],
            NeckPerched = [new(0.12f, 0.50f), new(0.34f, 0.55f), new(0.60f, 0.47f)],
            TailLength = 0.24f,
            TailHalfWidth = 0.15f,
            TailFork = -0.03f,
            TailLift = 4,
            LegLength = 0.47f,
            LegRadius = 0.021f,
            ToeLength = 0.16f,
            HasWebbedFeet = true,
            FloatHeight = 0.10f,
            WingLength = 1.18f,
            WingFront = [0.17f, 0.25f, 0.25f, 0.14f, -0.08f],
            WingRear = [-0.30f, -0.29f, -0.26f, -0.23f, -0.20f],
            WingFingers = 0.45f,
            FoldedWingTip = -0.66f,
            FoldedCover = 0.86f,
        },
        Flight = new()
        {
            Speed = 7.4f,
            WingbeatsPerSecond = 2.6f,
            FlapAngle = 0.62f,
            Gliding = 0.08f,
            GlideArch = 0.12f,
            Formation = Formation.Vee,
            Spacing = 1.9f,
            Restlessness = 0.55f,
            WalkingSpeed = 0.55f,
            SwimmingSpeed = 0.55f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                along > 0.80f ? White                                   // the rump, and below the tail
                : along > 0.62f && up < -0.2f ? White
                : up > 0.25f ? DarkBrown
                : along < 0.30f ? PaleBreast
                : Brown,
            // The strap runs from cheek to cheek under the chin, as if to hold on a hat.
            Head = direction => direction.Z < 0.50f && direction.Z > -0.75f && direction.Y < 0.24f ? White : Black,
            Neck = (along, up) => along < 0.10f ? PaleBreast : along > 0.90f && up < 0.3f ? White : Black,
            Wing = (span, chord) => span > 0.72f || chord > 0.66f ? Hex(0x3A322D) : Brown,
            Underwing = (_, chord) => chord > 0.5f ? Hex(0x6A6058) : Hex(0x8A7A6A),
            Tail = (_, along) => along < 0.25f ? White : Black,
            Bill = Black,
            Legs = Hex(0x2A2826),
        },
    };
}
