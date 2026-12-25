using System.Numerics;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>Flamingos: a small bird in the middle of a great deal of neck and leg.</summary>
public static class Flamingos
{
    static readonly Vector3 Pink = Hex(0xEF96A6);
    static readonly Vector3 PalePink = Hex(0xF6BFC4);
    static readonly Vector3 Crimson = Hex(0xCF3148);
    static readonly Vector3 Maroon = Hex(0x47101A);

    /// <summary>
    /// The bill is bent in the middle, and that only makes sense upside down: then the tip lies flat on the water, and
    /// the bird pumps the soup through it with its tongue. It is the pigment in that soup that makes it pink.
    /// </summary>
    public static readonly BirdSpecies LesserFlamingo = new()
    {
        Name = "Lesser flamingo",
        Latin = "Phoeniconaias minor",
        Scale = 0.88f,
        RealLength = 0.85f,
        Shape = new()
        {
            HalfWidth = 0.205f,
            HalfHeight = 0.235f,
            Pitch = 10,
            HeadRadius = 0.088f,
            HeadFlying = new(0.02f, 1.42f),
            HeadPerched = new(1.02f, 0.60f),
            HeadTilt = 32,
            EyeSize = 0.20f,
            BillLength = 0.25f,
            BillRadius = 0.058f,
            BillDepth = 1.15f,
            BillHook = 0.62f,
            BillTaper = 2.6f,
            NeckRadius = 0.043f,
            NeckFlying = [new(0.00f, 0.68f), new(0.00f, 1.05f)],
            NeckPerched = [new(0.04f, 0.56f), new(0.26f, 0.72f), new(0.60f, 0.60f), new(0.93f, 0.46f)],
            HeadFeeding = new(-1.01f, 0.62f),
            NeckFeeding = [new(0.00f, 0.58f), new(-0.32f, 0.80f), new(-0.72f, 0.86f), new(-0.92f, 0.76f)],
            FeedingTilt = 152,
            TailLength = 0.20f,
            TailHalfWidth = 0.12f,
            LegLength = 1.30f,
            LegRadius = 0.021f,
            AnkleBack = 0.09f,
            ToeLength = 0.15f,
            HasWebbedFeet = true,
            LegsTrail = true,
            WingLength = 1.12f,
            WingFront = [0.15f, 0.21f, 0.20f, 0.12f, -0.06f],
            WingRear = [-0.27f, -0.27f, -0.25f, -0.22f, -0.18f],
            WingFingers = 0.4f,
            FoldedWingTip = -0.60f,
            FoldedCover = 0.78f,
        },
        Flight = new()
        {
            Speed = 7.0f,
            WingbeatsPerSecond = 2.6f,
            FlapAngle = 0.58f,
            Gliding = 0.12f,
            Formation = Formation.Line,
            Spacing = 1.9f,
            Restlessness = 0.55f,
            WalkingSpeed = 0.9f,
            OnOneLeg = 0.35f,
            Marches = true,
        },
        Plumage = new()
        {
            Body = (along, up) => up < -0.4f ? PalePink : Pink,
            Head = _ => Pink,
            Neck = (_, _) => Pink,
            Wing = (span, chord) => chord > 0.58f || span > 0.78f ? Black
                : chord > 0.36f && span < 0.7f ? Crimson
                : Pink,
            Underwing = (span, chord) => chord > 0.52f || span > 0.76f ? Black : Crimson,
            Tail = (_, _) => Pink,
            Bill = Maroon,
            BillTip = Black,
            Legs = Hex(0xC02F3C),
            Eye = Hex(0x1A0608),
            EyeRing = Hex(0xE8842A),
        },
    };
}
