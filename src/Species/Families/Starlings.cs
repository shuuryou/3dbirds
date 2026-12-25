using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>Starlings, which are only really themselves in a cloud of hundreds.</summary>
public static class Starlings
{
    public static readonly BirdSpecies Starling = new()
    {
        Name = "Starling",
        Latin = "Sturnus vulgaris",
        Scale = 0.46f,
        RealLength = 0.21f,
        Shape = new()
        {
            HalfWidth = 0.225f,
            HalfHeight = 0.235f,
            Pitch = 42,
            HeadRadius = 0.165f,
            HeadFlying = new(0.09f, 0.48f),
            BillLength = 0.23f,
            BillRadius = 0.036f,
            BillHook = 0,
            TailLength = 0.42f,
            TailHalfWidth = 0.15f,
            TailFork = 0.02f,
            TailLift = 16,
            LegLength = 0.52f,
            LegRadius = 0.018f,
            WingLength = 1.0f,
            // Short, pointed triangles: in flight a starling is a four-pointed star.
            WingFront = [0.18f, 0.27f, 0.20f, 0.02f, -0.26f],
            WingRear = [-0.30f, -0.30f, -0.29f, -0.32f, -0.36f],
            WingFingers = 0.15f,
            FoldedWingTip = -0.70f,
        },
        Flight = new()
        {
            Speed = 9f,
            WingbeatsPerSecond = 7f,
            FlapAngle = 0.85f,
            Gliding = 0.25f,
            Spacing = 0.95f,
            Restlessness = 1f,
        },
        Plumage = new()
        {
            // Black at first sight, but with a green and purple sheen.
            Body = (along, up) =>
                up > 0.2f ? Hex(0x2D3A36)
                : along < 0.4f ? Hex(0x372E42)
                : Hex(0x27282F),
            Head = direction => direction.Y > 0.2f ? Hex(0x2D2C3B) : Hex(0x2D3A3A),
            Wing = (_, chord) => chord > 0.5f ? Hex(0x4A4037) : Hex(0x2F2F33),
            Underwing = (_, chord) => chord > 0.45f ? Hex(0x6B645C) : Hex(0x4B443E),
            Tail = (_, _) => Hex(0x38322E),
            Bill = Hex(0xE0BC4A),
            Legs = Hex(0xA0523A),
        },
    };
}
