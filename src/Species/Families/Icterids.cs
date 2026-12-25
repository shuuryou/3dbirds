using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>
/// The blackbirds of America. The settlers named them after the one they knew from home, but they are no relatives of
/// it: that one is a thrush. In winter they roost together by the hundred thousand.
/// </summary>
public static class Icterids
{
    /// <summary>A hood as yellow as a taxi, and a voice like a rusty gate.</summary>
    public static readonly BirdSpecies YellowHeadedBlackbird = new()
    {
        Name = "Yellow-headed blackbird",
        Latin = "Xanthocephalus xanthocephalus",
        Scale = 0.60f,
        RealLength = 0.25f,
        Shape = new()
        {
            HalfWidth = 0.23f,
            HalfHeight = 0.245f,
            Pitch = 38,
            HeadRadius = 0.182f,
            HeadFlying = new(0.12f, 0.48f),
            BillLength = 0.22f,
            BillRadius = 0.052f,
            BillHook = 0,
            BillTaper = 1.2f,               // a straight, sharp cone
            TailLength = 0.66f,
            TailHalfWidth = 0.18f,
            TailFork = -0.03f,
            TailLift = 19,
            LegLength = 0.52f,
            LegRadius = 0.019f,
            WingLength = 1.10f,
            WingFront = [0.18f, 0.26f, 0.23f, 0.08f, -0.16f],
            WingRear = [-0.28f, -0.31f, -0.31f, -0.32f, -0.32f],
            WingFingers = 0.35f,
            FoldedWingTip = -0.70f,
        },
        Flight = new()
        {
            Speed = 8.2f,
            WingbeatsPerSecond = 6f,
            FlapAngle = 0.90f,
            Bounding = 0.22f,
            Spacing = 1.25f,
            Restlessness = 1.1f,
            WalkingSpeed = 0.55f,
        },
        Plumage = new()
        {
            Body = (along, up) => along < 0.24f && up < 0.55f ? Hex(0xE89A16)       // the bib goes with the hood
                : up > 0.2f ? Hex(0x24232B) : Hex(0x1E1D24),
            Head = direction =>
            {
                bool isMask = direction.Z > 0.62f && direction.Y is > -0.35f and < 0.30f;
                return isMask ? Hex(0x1C1A1E) : Hex(0xEC9E18);
            },
            // Only while flying does one see that there is white in the wing.
            Wing = (span, chord) => chord < 0.32f && span is > 0.36f and < 0.60f ? Hex(0xF0EDE4)
                : chord > 0.5f ? Hex(0x2B2931) : Hex(0x222029),
            Underwing = (_, chord) => chord < 0.4f ? Hex(0x2A2830) : Hex(0x3A3740),
            Tail = (_, _) => Hex(0x201E25),
            Bill = Hex(0x2A282C),
            Legs = Hex(0x232024),
        },
    };

    /// <summary>She leaves the taxi to him and wears brown, with a yellow scarf.</summary>
    public static readonly BirdSpecies YellowHeadedBlackbirdHen = YellowHeadedBlackbird with
    {
        Name = "Yellow-headed blackbird (female)",
        Scale = 0.53f,
        RealLength = 0.22f,
        Plumage = YellowHeadedBlackbird.Plumage with
        {
            Body = (along, up) => along < 0.24f && up < 0.25f ? Hex(0xD9A83C)
                : along < 0.45f && up < -0.2f ? Hex(0xA58E70)
                : up > 0.2f ? Hex(0x51433A) : Hex(0x5C4C40),
            Head = direction =>
                direction.Y < -0.05f && direction.Z > -0.3f ? Hex(0xDDAE44)
                : direction.Y is > 0.22f and < 0.50f && direction.Z > 0 ? Hex(0xC79A44)     // eyebrow
                : Hex(0x5A493C),
            Wing = (_, chord) => chord > 0.5f ? Hex(0x443830) : Hex(0x54463B),
            Underwing = (_, chord) => chord < 0.4f ? Hex(0x5E5046) : Hex(0x75675B),
            Tail = (_, _) => Hex(0x40352E),
            Bill = Hex(0x4A3F38),
        },
    };

    /// <summary>
    /// All black until it opens its wings. Then there are two red patches on its shoulders, and everybody has seen that
    /// this reed belongs to somebody.
    /// </summary>
    public static readonly BirdSpecies RedWingedBlackbird = YellowHeadedBlackbird with
    {
        Name = "Red-winged blackbird",
        Latin = "Agelaius phoeniceus",
        Scale = 0.55f,
        RealLength = 0.22f,
        Plumage = YellowHeadedBlackbird.Plumage with
        {
            Body = (_, up) => up > 0.2f ? Hex(0x25242C) : Hex(0x1F1E25),
            Head = _ => Hex(0x222129),
            Wing = (span, chord) =>
                span < 0.42f && chord < 0.38f ? Hex(0xDB3A1E)
                : span < 0.45f && chord < 0.56f ? Hex(0xF0C04A)
                : Hex(0x25232B),
        },
    };
}
