using System.Numerics;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>Swallows, all wing and hardly any leg.</summary>
public static class Swallows
{
    static readonly Vector3 SwallowBlue = Hex(0x252D46);

    public static readonly BirdSpecies BarnSwallow = new()
    {
        Name = "Barn swallow",
        Latin = "Hirundo rustica",
        Scale = 0.44f,
        RealLength = 0.18f,
        Shape = new()
        {
            HalfWidth = 0.19f,
            HalfHeight = 0.19f,
            Pitch = 22,
            HeadRadius = 0.155f,
            HeadFlying = new(0.07f, 0.42f),
            BillLength = 0.07f,
            BillRadius = 0.045f,
            BillDepth = 0.6f,
            TailLength = 1.20f,
            TailHalfWidth = 0.26f,
            TailFork = 0.80f,
            TailLift = 18,
            LegLength = 0.41f,
            LegRadius = 0.011f,
            ToeLength = 0.10f,
            WingLength = 1.35f,
            // Long, narrow and swept back to a point, without a gap anywhere.
            WingFront = [0.15f, 0.25f, 0.23f, 0.05f, -0.30f],
            WingRear = [-0.23f, -0.20f, -0.16f, -0.19f, -0.34f],
            WingFingers = 0,
            FoldedWingTip = -0.92f,
        },
        Flight = new()
        {
            Speed = 9.5f,
            WingbeatsPerSecond = 5f,
            FlapAngle = 0.85f,
            Gliding = 0.4f,
            Spacing = 1.8f,
            Restlessness = 1.1f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                up > 0.15f ? SwallowBlue
                : along < 0.20f ? SwallowBlue                   // the band across the breast
                : Hex(0xEFE0CB),
            Head = direction =>
                direction.Z > 0.80f && direction.Y > 0 || direction.Y < -0.25f && direction.Z > -0.5f
                    ? Hex(0x8C4030)                             // forehead and throat
                    : SwallowBlue,
            Wing = (_, chord) => chord < 0.45f ? SwallowBlue : Hex(0x2B2F3E),
            Underwing = (_, chord) => chord < 0.42f ? Hex(0xE6D6BF) : Hex(0x5B5A60),
            Tail = (side, along) =>
                along is > 0.55f and < 0.70f && MathF.Abs(side) < 0.9f ? White : Hex(0x252B40),
            Legs = Hex(0x2A2224),
        },
    };
}
