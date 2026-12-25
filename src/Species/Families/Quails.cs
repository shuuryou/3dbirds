using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>
/// Round birds on fast legs. They can fly, and will if there is really no other way, but as long as there is a road
/// they run, all in one line.
/// </summary>
public static class Quails
{
    static readonly Vector3 SlateGray = Hex(0x8790A0);
    static readonly Vector3 Cream = Hex(0xE0CFA6);
    static readonly Vector3 Chestnut = Hex(0x9C4524);
    static readonly Vector3 Black = Hex(0x1E1B1E);

    /// <summary>The black comma on its forehead is made of six feathers that lie in each other like spoons.</summary>
    public static readonly BirdSpecies GambelsQuail = new()
    {
        Name = "Gambel's quail",
        Latin = "Callipepla gambelii",
        Scale = 0.72f,
        RealLength = 0.25f,
        Shape = new()
        {
            HalfWidth = 0.31f,
            HalfHeight = 0.33f,
            Pitch = 30,
            HeadRadius = 0.165f,
            HeadFlying = new(0.20f, 0.50f),
            HeadPerched = new(0.56f, 0.33f),
            Topknot = 0.27f,
            BillLength = 0.09f,
            BillRadius = 0.040f,
            BillDepth = 1.2f,
            BillHook = 0.25f,
            TailLength = 0.40f,
            TailHalfWidth = 0.14f,
            TailLift = 12,
            LegLength = 0.50f,
            LegRadius = 0.022f,
            Print = PrintShape.Crane,
            WingLength = 0.82f,
            WingFront = [0.18f, 0.26f, 0.26f, 0.18f, 0.02f],
            WingRear = [-0.28f, -0.32f, -0.33f, -0.30f, -0.18f],
            WingFingers = 0.5f,
            FoldedWingTip = -0.48f,
            FoldedCover = 0.6f,
        },
        Flight = new()
        {
            Speed = 7,
            WingbeatsPerSecond = 9,
            Gliding = 0.4f,
            WalkingSpeed = 1.4f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                along is > 0.42f and < 0.62f && up < -0.35f ? Black                 // the patch on the belly
                : along > 0.30f && up < -0.10f ? Cream
                : along > 0.45f && up < 0.30f ? Chestnut                            // the flanks
                : SlateGray,
            Head = direction =>
                direction.Y > 0.52f ? Chestnut
                : direction.Y > 0.34f ? Hex(0xEDE8DC)                               // the white line round the face
                : direction.Z > 0.05f ? Black
                : direction.Z > -0.20f ? Hex(0xEDE8DC)
                : SlateGray,
            Wing = (_, chord) => chord > 0.55f ? Hex(0x6C7078) : Hex(0x7F8794),
            Tail = (_, _) => Hex(0x808896),
            Bill = Black,
            Legs = Hex(0x6E6A66),
        },
    };

    /// <summary>Three weeks old, with the comma already in place.</summary>
    public static readonly BirdSpecies GambelsQuailChick = GambelsQuail with
    {
        Name = "Gambel's quail (chick)",
        Scale = 0.34f,
        RealLength = 0.09f,
        Shape = GambelsQuail.Shape with
        {
            HeadRadius = 0.225f,
            HeadPerched = new(0.47f, 0.34f),
            Topknot = 0.20f,
            EyeSize = 0.20f,
            TailLength = 0.16f,
            TailHalfWidth = 0.07f,
            LegLength = 0.54f,
            LegRadius = 0.030f,
            WingLength = 0.6f,
        },
        Plumage = GambelsQuail.Plumage with
        {
            Body = (along, up) => up > 0.25f && (along * 5 % 1) < 0.5f ? Hex(0x7A5536) : up > 0 ? Hex(0xB08A5C)
                : Hex(0xD8C49C),
            Head = direction => direction.Y > 0.45f ? Hex(0x8A5630) : Hex(0xD2B886),
            Wing = (_, chord) => chord > 0.5f ? Hex(0x7A5C40) : Hex(0xA07C54),
            Tail = (_, _) => Hex(0x8A6A48),
            Bill = Hex(0x8A6A50),
        },
    };
}
