using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>Pigeons. Their ancestors lived on sea cliffs, and to them a city is just that.</summary>
public static class Pigeons
{
    public static readonly BirdSpecies FeralPigeon = new()
    {
        Name = "Feral pigeon",
        Latin = "Columba livia domestica",
        Scale = 0.68f,
        RealLength = 0.33f,
        Shape = new()
        {
            HalfWidth = 0.235f,
            HalfHeight = 0.255f,
            Pitch = 34,
            HeadRadius = 0.125f,
            HeadFlying = new(0.12f, 0.50f),
            HeadPerched = new(0.52f, 0.33f),
            EyeSize = 0.17f,
            BillLength = 0.12f,
            BillRadius = 0.030f,
            BillHook = 0.15f,
            TailLength = 0.52f,
            TailHalfWidth = 0.19f,
            TailFork = -0.04f,
            TailLift = 16,
            LegLength = 0.46f,
            LegRadius = 0.022f,
            WingLength = 1.10f,
            WingFront = [0.20f, 0.28f, 0.26f, 0.10f, -0.16f],
            WingRear = [-0.30f, -0.31f, -0.27f, -0.26f, -0.28f],
            WingFingers = 0.30f,
            FoldedWingTip = -0.74f,
            FoldedCover = 0.55f,
        },
        Flight = new()
        {
            Speed = 8.5f,
            WingbeatsPerSecond = 4.8f,
            FlapAngle = 1.0f,
            Gliding = 0.25f,
            Spacing = 1.5f,
            Restlessness = 0.9f,
            WalkingSpeed = 0.40f,           // three steps per second for one of 33 cm, as in Frankfurt
        },
        Plumage = new()
        {
            Body = (along, up) =>
                along < 0.12f ? up > 0 ? Hex(0x3E6E60) : Hex(0x6C5378)          // the sheen of the neck
                : along > 0.75f && up > 0.3f ? Hex(0xD5DADF)                    // pale rump
                : Hex(0x757F8D),
            Head = direction => direction.Y < -0.55f ? Hex(0x3E6E60) : Hex(0x4C5663),
            Wing = (span, chord) =>
                span < 0.55f && chord is > 0.42f and < 0.56f or > 0.68f and < 0.82f ? Hex(0x2B2C33) // two bars
                : span > 0.8f || chord > 0.9f ? Hex(0x5F6773)
                : Hex(0x9CA5B1),
            Underwing = (_, chord) => chord < 0.8f ? Hex(0xE3E7EA) : Hex(0xA3ABB4),
            Tail = (_, along) => along > 0.78f ? Hex(0x34363F) : Hex(0x757F8D),
            Bill = Hex(0x3A3A40),
            Legs = Hex(0xC24F54),
            EyeRing = Hex(0xDC6A2A),
        },
    };

    // Their ancestors were bred for looks, escaped, and mixed. So no two pigeons in a square are alike.

    public static readonly BirdSpecies CheckeredPigeon = FeralPigeon with
    {
        Name = "Feral pigeon, checkered",
        Plumage = FeralPigeon.Plumage with
        {
            Wing = (span, chord) =>
                span > 0.8f || chord > 0.9f ? Hex(0x4A505B)
                : chord < 0.65f && ((int)(span * 7) + (int)(chord * 6)) % 2 == 0 ? Hex(0x2B2C33)
                : Hex(0x8D96A3),
        },
    };

    public static readonly BirdSpecies DarkPigeon = FeralPigeon with
    {
        Name = "Feral pigeon, dark",
        Plumage = FeralPigeon.Plumage with
        {
            Body = (along, up) => along < 0.12f ? up > 0 ? Hex(0x2F5A4E) : Hex(0x55405F) : Hex(0x3B3F49),
            Head = direction => direction.Y < -0.55f ? Hex(0x2F5A4E) : Hex(0x2C3038),
            Wing = (_, chord) => chord is > 0.68f and < 0.82f ? Hex(0x1E1F24) : Hex(0x383B44),
            Tail = (_, along) => along > 0.78f ? Hex(0x1C1D22) : Hex(0x383B44),
        },
    };

    public static readonly BirdSpecies RustyPigeon = FeralPigeon with
    {
        Name = "Feral pigeon, rusty",
        Plumage = FeralPigeon.Plumage with
        {
            Body = (along, up) => along < 0.14f ? Hex(0x744438) : up < 0 ? Hex(0xB9AAA2) : Hex(0xC4B6AC),
            Head = direction => direction.Y < -0.55f ? Hex(0x744438) : Hex(0x98847A),
            Wing = (span, chord) =>
                span < 0.55f && chord is > 0.42f and < 0.56f or > 0.68f and < 0.82f ? Hex(0x6C3C2E)
                : span > 0.8f || chord > 0.9f ? Hex(0xB09E94)
                : Hex(0xCBB9AC),
            Tail = (_, _) => Hex(0xC4B6AC),
            Bill = Hex(0x6A5048),
        },
    };

    public static readonly BirdSpecies WhitePigeon = FeralPigeon with
    {
        Name = "Feral pigeon, white",
        Plumage = FeralPigeon.Plumage with
        {
            // Nearly white: a great-grandparent left a few dark feathers.
            Body = (along, up) => along is > 0.30f and < 0.48f && up > 0.4f ? Hex(0x6B717C) : Hex(0xE4E2DC),
            Head = direction => direction.Y > 0.6f ? Hex(0x7A808A) : Hex(0xE4E2DC),
            Wing = (span, chord) => span is > 0.30f and < 0.5f && chord > 0.6f ? Hex(0x6B717C) : Hex(0xE8E6E0),
            Underwing = (_, _) => Hex(0xEDECE8),
            Tail = (_, _) => Hex(0xE4E2DC),
            Bill = Hex(0xC9A89A),
        },
    };
}
