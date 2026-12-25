using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>Owls: a face like a dish, eyes in front, and feathers so soft that nobody hears them come.</summary>
public static class Owls
{
    /// <summary>
    /// The white lady of every ruin and church tower. Its face is an ear: the two hollows catch the rustle of a
    /// mouse and lead it to the ears behind the rim, and it can strike in complete darkness. Half of all ghost
    /// stories about old castles are probably about this bird.
    /// </summary>
    public static readonly BirdSpecies BarnOwl = new()
    {
        Name = "Barn owl",
        Latin = "Tyto alba",
        Scale = 0.95f,
        RealLength = 0.35f,
        Shape = new()
        {
            HalfWidth = 0.235f,
            HalfHeight = 0.235f,
            Pitch = 66,
            HeadRadius = 0.235f,
            HeadFlying = new(0.06f, 0.47f),
            HeadPerched = new(0.52f, 0.17f),
            HeadTilt = 6,
            FaceFlatness = 1,
            EyeForward = 1.20f,
            EyeSize = 0.15f,
            BillLength = 0.07f,
            BillRadius = 0.032f,
            BillDepth = 1.5f,
            BillHook = 0.9f,
            BillTaper = 1.8f,
            TailLength = 0.28f,
            TailHalfWidth = 0.17f,
            TailLift = 24,
            LegLength = 0.66f,
            LegRadius = 0.034f,             // feathered down to the toes
            ToeLength = 0.13f,
            Print = PrintShape.Parrot,
            AnkleBack = 0.08f,
            WingLength = 1.50f,
            // Long, broad and blunt: a lot of wing for little bird, so it can fly as slowly as it likes.
            WingFront = [0.19f, 0.27f, 0.27f, 0.19f, 0.01f],
            WingRear = [-0.30f, -0.37f, -0.38f, -0.35f, -0.20f],
            WingFingers = 0.20f,
            FoldedWingTip = -0.73f,
            FoldedCover = 0.55f,
        },
        Flight = new()
        {
            Speed = 4.4f,
            WingbeatsPerSecond = 2.6f,
            FlapAngle = 0.80f,
            Gliding = 0.45f,
            Spacing = 4,
            Restlessness = 0.4f,
        },
        Plumage = new()
        {
            Body = (along, up) => up > 0.25f ? GoldAndGray(along * 9) : Hex(0xF4F0E8),
            Head = FaceAndHood,
            Wing = (span, chord) => chord < 0.55f ? GoldAndGray(span * 13 + chord * 4)
                : (int)(span * 11) % 3 == 0 ? Hex(0xA98557) : Hex(0xD9B783),
            Underwing = (_, _) => Hex(0xF3F0EA),
            Tail = (_, along) => (int)(along * 5) % 2 == 0 ? Hex(0xDDBE8E) : Hex(0xB08E60),
            Bill = Hex(0xE6D9C6),
            Legs = Hex(0xEDE6DA),
        },
    };

    /// <summary>A veil of gray over gold. From afar it is one soft color, from nearby it has a grain.</summary>
    static Vector3 GoldAndGray(float place) =>
        (int)place % 3 == 0 ? Hex(0xA79F98) : Hex(0xCFA468);

    /// <summary>A white heart with a brown seam. The notch at the top is where the two dishes meet.</summary>
    static Vector3 FaceAndHood(Vector3 direction)
    {
        float side = MathF.Abs(direction.X);
        float notch = 0.34f * MathF.Max(1 - side / 0.30f, 0) * MathF.Max(direction.Y, 0);
        float face = direction.Z - notch;
        if (face > 0.52f) return Hex(0xFAF7F2);
        if (face > 0.30f) return Hex(0x9C6E3E);
        return direction.Y > -0.25f ? GoldAndGray(direction.Y * 7 + 9) : Hex(0xF4F0E8);
    }
}
