using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>Sparrows: thick bills, dusty colors, and always a discussion going on.</summary>
public static class Sparrows
{
    public static readonly BirdSpecies HouseSparrow = new()
    {
        Name = "House sparrow",
        Latin = "Passer domesticus",
        Scale = 0.46f,
        RealLength = 0.15f,
        Shape = new()
        {
            // Chunky, with a big flat head and the short, thick bill of a seed eater.
            HalfWidth = 0.265f,
            HalfHeight = 0.27f,
            Pitch = 36,
            HeadRadius = 0.205f,
            HeadFlying = new(0.12f, 0.43f),
            BillLength = 0.15f,
            BillRadius = 0.062f,
            BillDepth = 1.05f,
            TailLength = 0.60f,
            TailHalfWidth = 0.13f,
            TailFork = 0.04f,
            TailLift = 23,
            LegLength = 0.46f,
            LegRadius = 0.017f,
            WingLength = 0.88f,
            WingFront = [0.17f, 0.24f, 0.23f, 0.14f, -0.04f],
            WingRear = [-0.27f, -0.30f, -0.31f, -0.30f, -0.21f],
            WingFingers = 0.35f,
            FoldedCover = 0.55f,
        },
        Flight = new()
        {
            Speed = 7f,
            WingbeatsPerSecond = 9f,
            FlapAngle = 0.95f,
            Bounding = 0.5f,
            Spacing = 1.1f,
            Restlessness = 1.7f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                along < 0.15f && up < -0.50f ? Hex(0x26211F)                    // the bib runs down the breast
                : up > 0.35f && along > 0.72f ? Hex(0x8C857A)                   // gray rump
                : up > 0.35f ? Hex(0x6A5340)
                : up < -0.6f ? Hex(0xC2BCB0)
                : Hex(0xA39D94),
            Head = direction =>
            {
                float aside = MathF.Abs(direction.X);
                if (direction.Y > 0.58f) return Hex(0x6C6967);                  // gray crown
                bool isThroat = direction.Y < -0.15f && direction.Z > 0.1f && aside < 0.62f;
                bool isMask = direction.Z > 0.55f && direction.Y < 0.35f;       // from the bill to the eye
                if (isThroat || isMask) return Hex(0x211C1B);
                bool isChestnut = direction.Y > 0.18f || direction.Z < -0.45f;
                return isChestnut ? Hex(0x6A3F28) : Hex(0xE0DBD0);              // and a pale cheek
            },
            Wing = (span, chord) =>
                chord is > 0.30f and < 0.44f && span < 0.6f ? Hex(0xF0E9DC)     // one white bar
                : chord < 0.30f ? Hex(0x6E4830)
                : Hex(0x574636),
            Underwing = (_, chord) => chord < 0.45f ? Hex(0xCFC9BD) : Hex(0x9A9085),
            Tail = (_, _) => Hex(0x55432F),
            Bill = Hex(0x2B2828),
            Legs = Hex(0xA87B62),
        },
    };

    public static readonly BirdSpecies HouseSparrowHen = HouseSparrow with
    {
        Name = "House sparrow (female)",
        Plumage = HouseSparrow.Plumage with
        {
            Body = (along, up) =>
                up > 0.35f && along > 0.72f ? Hex(0x837A6C)
                : up > 0.35f ? Hex(0x6B5E4C)
                : up < -0.6f ? Hex(0xC4BBAB)
                : Hex(0xA69D8E),
            Head = direction =>
            {
                bool isBrow = direction.Y is > 0.30f and < 0.62f && direction.Z < 0.5f;
                if (isBrow) return Hex(0xD6C6A6);                               // the pale line behind the eye
                return direction.Y > 0.05f ? Hex(0x675A48) : Hex(0xA79C8B);
            },
            Wing = (span, chord) =>
                chord is > 0.30f and < 0.44f && span < 0.6f ? Hex(0xE3D8C2)
                : chord < 0.30f ? Hex(0x70604A)
                : Hex(0x574A3B),
            Bill = Hex(0x9A866A),
        },
    };
}
