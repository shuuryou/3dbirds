using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>Crows, jays and magpies: broad wings, and a plan.</summary>
public static class Crows
{
    /// <summary>
    /// The kuukkeli of the northern forest, always in the same small family, silent and very curious. It turns up at
    /// every campfire, and lumberjacks took it for the soul of a colleague.
    /// </summary>
    public static readonly BirdSpecies SiberianJay = new()
    {
        Name = "Siberian jay",
        Latin = "Perisoreus infaustus",
        Scale = 0.62f,
        RealLength = 0.30f,
        Shape = new()
        {
            HalfWidth = 0.27f,
            HalfHeight = 0.28f,
            Pitch = 32,
            HeadRadius = 0.205f,
            HeadFlying = new(0.13f, 0.44f),
            EyeSize = 0.17f,
            BillLength = 0.13f,
            BillRadius = 0.034f,
            BillHook = 0.08f,
            TailLength = 0.86f,
            TailHalfWidth = 0.21f,
            TailFork = -0.16f,
            TailLift = 18,
            LegLength = 0.50f,
            LegRadius = 0.018f,
            WingLength = 1.02f,
            // Broad and round: made for turning between the trees, not for distance.
            WingFront = [0.17f, 0.25f, 0.26f, 0.19f, 0.02f],
            WingRear = [-0.30f, -0.35f, -0.36f, -0.33f, -0.18f],
            WingFingers = 0.7f,
            FoldedWingTip = -0.60f,
            FoldedCover = 0.55f,
        },
        Flight = new()
        {
            Speed = 6.8f,
            WingbeatsPerSecond = 4.6f,
            FlapAngle = 0.9f,
            Gliding = 0.45f,
            Spacing = 1.7f,
            Restlessness = 1.2f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                along > 0.72f ? Hex(0xC06A2C)                               // rusty rump and under the tail
                : up > 0.35f ? Hex(0x8E8378)
                : along < 0.25f ? Hex(0xB4AA9E)
                : Hex(0xBE9A78),
            Head = direction =>
                direction.Z > 0.72f && direction.Y < 0.30f ? Hex(0xCDBBA0)  // pale tuft over the nostrils
                : direction.Y > 0.10f ? Hex(0x4A3C34)                       // the dark cap
                : Hex(0x9A8E82),
            Wing = (span, chord) =>
                chord < 0.50f && span is > 0.12f and < 0.66f ? Hex(0xC4682A)    // the rusty patch
                : Hex(0x72675F),
            Underwing = (_, chord) => chord < 0.45f ? Hex(0xCB7C40) : Hex(0x9A8B7E),
            Tail = (side, _) => MathF.Abs(side) > 0.28f ? Hex(0xC8692A) : Hex(0x756A62),
            Bill = Hex(0x26221F),
            Legs = Hex(0x2B2624),
        },
    };

    /// <summary>
    /// All black, on foot when it can be, and never in a hurry. It drops walnuts on zebra crossings and waits for the
    /// lights before it fetches them.
    /// </summary>
    public static readonly BirdSpecies CarrionCrow = new()
    {
        Name = "Carrion crow",
        Latin = "Corvus corone",
        Scale = 0.88f,
        RealLength = 0.47f,
        Shape = new()
        {
            HalfWidth = 0.235f,
            HalfHeight = 0.245f,
            Pitch = 33,
            HeadRadius = 0.175f,
            HeadFlying = new(0.12f, 0.53f),
            HeadPerched = new(0.50f, 0.42f),
            EyeSize = 0.13f,
            BillLength = 0.245f,
            BillRadius = 0.052f,
            BillDepth = 1.15f,
            BillHook = 0.16f,
            BillTaper = 1.8f,
            TailLength = 0.56f,
            TailHalfWidth = 0.20f,
            TailFork = -0.07f,
            TailLift = 14,
            LegLength = 0.52f,
            LegRadius = 0.024f,
            ToeLength = 0.16f,
            WingLength = 1.24f,
            // As broad at the end as at the body, and the end is five separate fingers.
            WingFront = [0.20f, 0.28f, 0.28f, 0.17f, -0.05f],
            WingRear = [-0.30f, -0.34f, -0.35f, -0.36f, -0.30f],
            WingFingers = 0.95f,
            FoldedWingTip = -0.80f,
            FoldedCover = 0.52f,
        },
        Flight = new()
        {
            Speed = 7.6f,
            WingbeatsPerSecond = 3.3f,
            FlapAngle = 0.85f,
            Gliding = 0.22f,
            Spacing = 2.3f,
            Restlessness = 0.8f,
            WalkingSpeed = 0.62f,
            Waddle = 5,                     // the swagger of somebody with his hands in his pockets
        },
        Plumage = new()
        {
            // Black is only black in the shade. The feathers have a sheen of blue, and without it there is no shape.
            Body = (_, up) => up > 0.2f ? Hex(0x2B2E3A) : Hex(0x23252E),
            Head = direction => direction.Y > 0.2f ? Hex(0x2A2D3A) : Hex(0x20222B),
            Wing = (span, chord) => span > 0.6f || chord > 0.75f ? Hex(0x20222B) : Hex(0x2D313C),
            Underwing = (_, chord) => chord < 0.45f ? Hex(0x2A2C35) : Hex(0x3B3E48),
            Tail = (_, _) => Hex(0x22242D),
            Bill = Hex(0x1C1C21),
            Legs = Hex(0x1E1E22),
        },
    };

    /// <summary>
    /// The smallest crow and the one with the best address: jackdaws live in castles and church towers. They marry for
    /// life, and look at everybody with one very pale eye.
    /// </summary>
    public static readonly BirdSpecies Jackdaw = CarrionCrow with
    {
        Name = "Jackdaw",
        Latin = "Coloeus monedula",
        Scale = 0.72f,
        RealLength = 0.33f,
        Shape = CarrionCrow.Shape with
        {
            HalfWidth = 0.25f,
            HalfHeight = 0.26f,
            Pitch = 36,
            HeadRadius = 0.205f,
            HeadPerched = new(0.50f, 0.36f),
            EyeSize = 0.125f,
            EyeForward = 0.70f,             // both pale eyes show from the front
            EyeRingSize = 1.60f,
            BillLength = 0.155f,
            BillRadius = 0.044f,
            BillHook = 0.10f,
            BillTaper = 1.6f,
            LegLength = 0.50f,
            WingLength = 1.16f,
            WingFront = [0.19f, 0.26f, 0.25f, 0.13f, -0.10f],
            WingRear = [-0.30f, -0.33f, -0.33f, -0.33f, -0.28f],
            WingFingers = 0.7f,
        },
        Flight = CarrionCrow.Flight with
        {
            Speed = 7.2f,
            WingbeatsPerSecond = 4.4f,
            Spacing = 1.9f,
            InPairs = true,
            Restlessness = 1.1f,
            WalkingSpeed = 0.55f,
        },
        Plumage = CarrionCrow.Plumage with
        {
            Body = (along, up) => along < 0.10f && up > 0.05f ? Hex(0x8E96A4)          // the silver collar
                : up > 0.2f ? Hex(0x343846) : Hex(0x3E4350),
            Head = direction => direction.Y > 0.62f || direction.Z > 0.35f ? Hex(0x20222C)      // a black cap and face
                : direction.Z < 0.12f ? Hex(0x9AA2B0) : Hex(0x4E5462),
            Wing = (span, chord) => span > 0.6f || chord > 0.75f ? Hex(0x262935) : Hex(0x363B4B),
            EyeRing = Hex(0xCDD6DE),
        },
    };

    /// <summary>
    /// The same crow in a gray waistcoat. West of a line through the middle of Europe they are black, east of it they
    /// wear this, and along the line they marry each other. In winter the gray ones come over for a visit.
    /// </summary>
    public static readonly BirdSpecies HoodedCrow = CarrionCrow with
    {
        Name = "Hooded crow",
        Latin = "Corvus cornix",
        Plumage = CarrionCrow.Plumage with
        {
            Body = (along, up) =>
                along < 0.13f && up < 0.35f ? Hex(0x24262F)                 // the bib
                : along > 0.88f ? Hex(0x3A3C44)
                : up > 0.3f ? Hex(0x85827F) : Hex(0x928E89),
            Underwing = (_, chord) => chord < 0.40f ? Hex(0x8D8A86) : Hex(0x383A43),
        },
    };
}
