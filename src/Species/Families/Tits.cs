using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>Tits, small and round, in ever-changing parties.</summary>
public static class Tits
{
    /// <summary>Also a good start for other small birds, such as the robin in Thrushes.cs.</summary>
    public static readonly Shape TitShape = new()
    {
        HalfWidth = 0.28f,
        HalfHeight = 0.29f,
        Pitch = 36,
        HeadRadius = 0.235f,
        HeadFlying = new(0.13f, 0.42f),
        BillLength = 0.10f,
        BillRadius = 0.042f,
        TailLength = 0.58f,
        TailHalfWidth = 0.13f,
        TailLift = 18,
        LegLength = 0.48f,
        WingLength = 0.88f,
        // Broad and round, with a fan of separate feathers.
        WingFront = [0.16f, 0.24f, 0.25f, 0.19f, 0.02f],
        WingRear = [-0.27f, -0.31f, -0.33f, -0.31f, -0.17f],
        WingFingers = 0.45f,
    };

    public static readonly FlightStyle TitFlight = new()
    {
        Speed = 6f,
        WingbeatsPerSecond = 8.5f,
        FlapAngle = 1.05f,
        Bounding = 0.8f,
        Spacing = 1.15f,
        Restlessness = 1.8f,
    };

    /// <summary>The "snow fairy": Hokkaido's long-tailed tit, a ball of down with a pure white face.</summary>
    public static readonly BirdSpecies ShimaEnaga = new()
    {
        Name = "Shima-enaga (long-tailed tit)",
        Latin = "Aegithalos caudatus japonicus",
        Scale = 0.40f,
        RealLength = 0.14f,
        Shape = TitShape with
        {
            // Nearly as wide as it is long, with the head sunk into the shoulders: that makes the snowball.
            HalfWidth = 0.36f,
            HalfHeight = 0.36f,
            Pitch = 30,
            HeadRadius = 0.30f,
            HeadFlying = new(0.10f, 0.29f),
            HeadPerched = new(0.27f, 0.23f),
            EyeSize = 0.13f,
            EyeForward = 0.52f,
            BillLength = 0.06f,
            BillRadius = 0.034f,
            TailLength = 1.15f,
            TailHalfWidth = 0.10f,
            TailFork = -0.35f,
            TailLift = 20,
            LegLength = 0.52f,
        },
        Flight = TitFlight,
        Plumage = new()
        {
            Body = (along, up) =>
                up > 0.80f ? Hex(0x2A2328)                              // dark stripe down the back
                : up > 0.35f && along > 0.30f ? Hex(0xB08488)           // pink shoulders
                : along > 0.80f ? Hex(0xE3C6C3)
                : White,
            Head = _ => White,
            Wing = (span, chord) => span < 0.38f && chord > 0.55f ? Hex(0xE8E2DC) : Hex(0x33292B),
            Underwing = (_, chord) => chord < 0.4f ? White : Hex(0x8C8486),
            Tail = (side, _) => MathF.Abs(side) > 0.7f ? White : Black,
        },
    };

    public static readonly BirdSpecies LongTailedTit = ShimaEnaga with
    {
        Name = "Long-tailed tit",
        Latin = "Aegithalos caudatus europaeus",
        Shape = ShimaEnaga.Shape with
        {
            HalfWidth = 0.35f,
            HalfHeight = 0.36f,
            HeadRadius = 0.285f,
            EyeForward = 0.76f,                 // out of the black brow, in which nobody would see them
        },
        Plumage = ShimaEnaga.Plumage with
        {
            Head = direction =>
                MathF.Abs(direction.X) > 0.30f && direction.Y > 0.28f && direction.Z < 0.72f ? Black    // brow
                : direction.Y < 0.1f && direction.Z < 0 ? Hex(0xE9DAD4)
                : White,
        },
    };

    public static readonly BirdSpecies BlueTit = new()
    {
        Name = "Blue tit",
        Latin = "Cyanistes caeruleus",
        Scale = 0.44f,
        RealLength = 0.115f,
        Shape = TitShape,
        Flight = TitFlight,
        Plumage = new()
        {
            Body = (along, up) =>
                along < 0.07f ? up > 0.4f ? Hex(0x9FB3BE) : Hex(0x24365A)       // dark collar
                : up > 0.40f ? Hex(0x7F8F5C)
                : up < -0.97f && along is > 0.3f and < 0.6f ? Hex(0x59655F)     // thin belly stripe
                : Hex(0xE8CE4C),
            Head = direction =>
                direction.Y > 0.66f && direction.Z < 0.62f ? Hex(0x3C7CC0)      // blue cap
                : direction.Y is > 0.08f and < 0.34f ? Hex(0x1D2D4A)            // line through the eye
                : MathF.Abs(direction.X) < 0.20f && direction.Y is < -0.30f and > -0.62f ? Hex(0x1D2D4A)     // chin
                : White,
            Wing = (span, chord) =>
                chord is > 0.42f and < 0.56f && span < 0.6f ? White             // the wing bar
                : chord < 0.5f ? Hex(0x4F82B4)
                : Hex(0x5F809C),
            Underwing = (_, chord) => chord < 0.45f ? Hex(0xE9E6CF) : Hex(0x9AA6AE),
            Tail = (_, _) => Hex(0x4C80B2),
            Legs = Hex(0x4B5A70),
        },
    };

    public static readonly BirdSpecies GreatTit = BlueTit with
    {
        Name = "Great tit",
        Latin = "Parus major",
        Scale = 0.50f,
        RealLength = 0.14f,
        Shape = TitShape with
        {
            HalfWidth = 0.26f,
            HalfHeight = 0.27f,
            HeadRadius = 0.215f,
            HeadFlying = new(0.13f, 0.44f),
            BillLength = 0.13f,
            TailLength = 0.66f,
            TailLift = 23,
        },
        Plumage = BlueTit.Plumage with
        {
            Body = (along, up) =>
                along < 0.07f && up < 0.3f ? Black                              // the collar under the cheeks
                : up > 0.40f ? Mix(Hex(0x7E8A4C), Hex(0x6E8296), along * 1.6f - 0.6f)
                : up < -0.86f - 0.08f * along ? Black                           // the black tie
                : Hex(0xE6CB45),
            Head = direction =>
            {
                bool isCheek = MathF.Abs(direction.X) > 0.42f && direction.Y is < 0.14f and > -0.62f
                    && direction.Z is < 0.70f and > -0.80f;
                return isCheek ? White : Black;
            },
            Wing = (span, chord) =>
                chord is > 0.42f and < 0.56f && span < 0.6f ? White
                : chord < 0.5f ? Hex(0x66809A)
                : Hex(0x56626E),
            Tail = (side, _) => MathF.Abs(side) > 0.9f ? White : Hex(0x46566B),
        },
    };
}
