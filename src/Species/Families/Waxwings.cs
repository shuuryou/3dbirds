using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>
/// Waxwings, silky and well-mannered, except where berries are concerned. In some winters they come down from the north
/// by the thousand, and in others not at all. The old name for it was "the seven-year bird".
/// </summary>
public static class Waxwings
{
    public static readonly BirdSpecies BohemianWaxwing = new()
    {
        Name = "Bohemian waxwing",
        Latin = "Bombycilla garrulus",
        Scale = 0.50f,
        RealLength = 0.19f,
        Shape = new()
        {
            // Plump in front and short behind; the crest does the rest.
            HalfWidth = 0.265f,
            HalfHeight = 0.275f,
            Pitch = 44,
            HeadRadius = 0.190f,
            HeadFlying = new(0.12f, 0.45f),
            EyeSize = 0.13f,
            EyeForward = 0.50f,
            CrestLength = 0.46f,
            CrestSweep = 27,
            BillLength = 0.105f,
            BillRadius = 0.040f,
            BillHook = 0.12f,
            TailLength = 0.48f,
            TailHalfWidth = 0.15f,
            TailFork = 0.01f,
            TailLift = 29,
            LegLength = 0.46f,
            LegRadius = 0.016f,
            WingLength = 1.0f,
            // The pointed triangles of a starling. In a flock, from below, that is what people take them for.
            WingFront = [0.18f, 0.26f, 0.21f, 0.04f, -0.24f],
            WingRear = [-0.29f, -0.30f, -0.29f, -0.31f, -0.35f],
            WingFingers = 0.15f,
            FoldedWingTip = -0.62f,
            FoldedCover = 0.42f,
        },
        Flight = new()
        {
            Speed = 8f,
            WingbeatsPerSecond = 7.5f,
            FlapAngle = 0.9f,
            Bounding = 0.35f,
            Gliding = 0.12f,
            Spacing = 1.05f,
            Restlessness = 1.2f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                along > 0.76f && up < -0.05f ? Hex(0xA5502A)            // rust below the tail
                : along > 0.66f && up > 0 ? Hex(0x8C8886)               // a gray rump
                : up > 0.35f ? Hex(0x99785F)
                : along < 0.42f ? Hex(0xC09A7C)                         // the famous silk
                : Hex(0xB5A394),
            Head = direction =>
            {
                bool isMask = direction.Y is > -0.10f and < 0.24f && direction.Z > -0.35f;
                bool isBib = direction.Y < -0.38f && direction.Z > 0.25f && MathF.Abs(direction.X) < 0.55f;
                if (isMask || isBib) return Black;
                bool isForehead = direction.Z > 0.15f;
                return isForehead ? Hex(0xA9643C) : Hex(0xA87C60);
            },
            Wing = (span, chord) =>
                span is > 0.12f and < 0.42f && chord > 0.86f ? Hex(0xD8221C)        // the drops of sealing wax
                : span is > 0.42f and < 0.60f && chord is > 0.38f and < 0.62f ? White
                : span > 0.55f && chord > 0.84f ? Hex(0xF2C21E)                     // a yellow edge to the hand
                : chord > 0.52f ? Hex(0x35323A)
                : Hex(0x8E7566),
            Underwing = (_, chord) => chord > 0.45f ? Hex(0x8E8A8E) : Hex(0xBDB2A8),
            Tail = (_, along) =>
                along > 0.80f ? Hex(0xF7C81C)
                : along > 0.42f ? Hex(0x2A282E)
                : Hex(0x85827F),
            Bill = Hex(0x2B2729),
            Legs = Hex(0x2A2526),
        },
    };
}
