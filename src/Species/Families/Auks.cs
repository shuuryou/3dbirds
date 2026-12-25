using System.Numerics;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>
/// Auks, the penguins of the north, except that they can fly. Their wings are made for swimming, so in the air they
/// have to beat them like mad, and landing is mostly a matter of stopping.
/// </summary>
public static class Auks
{
    static readonly Vector3 Coat = Hex(0x1C1B1F);
    static readonly Vector3 Cheek = Hex(0xDEDCD8);

    /// <summary>
    /// The clown of the sea. In winter it takes the colors off its bill and goes to sea in plain gray.
    /// </summary>
    public static readonly BirdSpecies Puffin = new()
    {
        Name = "Atlantic puffin",
        Latin = "Fratercula arctica",
        Scale = 0.84f,
        RealLength = 0.28f,
        Shape = new()
        {
            HalfWidth = 0.29f,
            HalfHeight = 0.295f,
            Pitch = 52,
            HeadRadius = 0.200f,
            HeadFlying = new(0.10f, 0.47f),
            HeadPerched = new(0.60f, 0.21f),
            EyeSize = 0.15f,
            EyeForward = 0.46f,
            // As high as the head and as thin as an ax: a sail, not a cone.
            BillLength = 0.245f,
            BillRadius = 0.062f,
            BillDepth = 2.7f,
            BillHook = 0.22f,
            BillTaper = 1.9f,
            TailLength = 0.26f,
            TailHalfWidth = 0.11f,
            TailFork = -0.05f,
            TailLift = 34,
            LegLength = 0.52f,
            LegRadius = 0.028f,
            ToeLength = 0.19f,
            HasWebbedFeet = true,
            LegsTrail = true,
            WingLength = 0.86f,
            WingFront = [0.13f, 0.20f, 0.20f, 0.11f, -0.08f],
            WingRear = [-0.16f, -0.18f, -0.17f, -0.16f, -0.17f],
            WingFingers = 0.10f,
            FoldedWingTip = -0.60f,
            FoldedCover = 0.7f,
        },
        Flight = new()
        {
            Speed = 10f,
            WingbeatsPerSecond = 9f,
            FlapAngle = 0.80f,
            Spacing = 1.9f,
            Restlessness = 1.2f,
            WalkingSpeed = 0.65f,
            Waddle = 9,
            Clumsiness = 0.4f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                along < 0.13f ? Coat                                        // the collar goes all the way around
                : up > 0.12f || along > 0.93f ? Coat
                : White,
            Head = direction =>
            {
                float aside = MathF.Abs(direction.X);
                bool isCap = direction.Y > 0.25f && aside < 0.52f;
                bool isNapeOrThroat = direction.Z < -0.55f || direction.Y < -0.72f;
                if (isCap || isNapeOrThroat) return Coat;
                // The crease behind the eye that makes it look as if it has just had bad news.
                bool isCrease = direction.Z < 0.30f && MathF.Abs(direction.Y - 0.10f - 0.30f * direction.Z) < 0.09f;
                return isCrease ? Hex(0x77747A) : Cheek;
            },
            Wing = (_, chord) => chord > 0.6f ? Hex(0x2B282A) : Coat,
            Underwing = (_, chord) => chord < 0.45f ? Hex(0x8F8C8B) : Hex(0x5E5B5C),
            Tail = (_, _) => Coat,
            BillBands =
            [
                (0.10f, Hex(0xE8C98A)), (0.38f, Hex(0x47566A)), (0.47f, Hex(0xF0C25A)), (0.68f, Hex(0xDC4A20)),
                (0.74f, Hex(0xF0A048)), (1, Hex(0xDC4A20)),
            ],
            Legs = Hex(0xE85A18),
            Eye = Hex(0x1A1414),
            EyeRing = Hex(0xC8402A),
        },
    };

    /// <summary>On the way home. Somebody is waiting underground.</summary>
    public static readonly BirdSpecies PuffinWithFish = Puffin with
    {
        Name = "Atlantic puffin with fish",
        Shape = Puffin.Shape with { FishInBill = 4 },
    };
}
