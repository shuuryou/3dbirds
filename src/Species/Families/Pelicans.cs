using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>Pelicans, mostly bill.</summary>
public static class Pelicans
{
    public static readonly BirdSpecies Pelican = new()
    {
        Name = "Great white pelican",
        Latin = "Pelecanus onocrotalus",
        Scale = 1.05f,
        RealLength = 1.60f,
        Shape = new()
        {
            HalfWidth = 0.27f,
            HalfHeight = 0.28f,
            Pitch = 30,
            HeadRadius = 0.115f,
            HeadFlying = new(0.23f, 0.46f),
            HeadPerched = new(0.94f, 0.34f),
            HeadTilt = 34,
            EyeSize = 0.15f,
            BillLength = 0.74f,
            BillRadius = 0.052f,
            BillDepth = 0.55f,
            BillHook = 0.05f,
            HasPouch = true,
            NeckRadius = 0.088f,
            NeckFlying = [new(0.00f, 0.50f), new(0.10f, 0.58f)],
            NeckPerched = [new(0.34f, 0.40f), new(0.60f, 0.33f), new(0.82f, 0.24f)],
            TailLength = 0.32f,
            TailHalfWidth = 0.17f,
            TailLift = 12,
            LegLength = 0.50f,
            LegRadius = 0.030f,
            ToeLength = 0.20f,
            HasWebbedFeet = true,
            Print = PrintShape.Pelican,
            WingLength = 1.50f,
            WingFront = [0.16f, 0.27f, 0.27f, 0.16f, -0.02f],
            WingRear = [-0.26f, -0.25f, -0.22f, -0.21f, -0.18f],
            WingFingers = 1,
            FoldedWingTip = -0.70f,
            FoldedCover = 0.98f,
        },
        Flight = new()
        {
            Speed = 6.6f,
            WingbeatsPerSecond = 1.55f,
            FlapAngle = 0.55f,
            Gliding = 0.5f,
            Formation = Formation.Line,
            Spacing = 2.5f,
            Restlessness = 0.25f,
        },
        Plumage = new()
        {
            Body = (along, up) => along < 0.18f && up < -0.3f ? Hex(0xF3DFA8) : Hex(0xF6EFE8),
            Head = direction => direction.Z > 0.20f && direction.Y < 0.55f ? Hex(0xEDBB93) : Hex(0xFAF6EE),
            Neck = (_, _) => Hex(0xF8F1E8),
            Wing = (span, chord) => chord > 0.58f || span > 0.80f ? Hex(0x26252A) : Hex(0xF8F5EE),
            Tail = (_, _) => Hex(0xF3EEE4),
            Bill = Hex(0xCDB48A),
            BillTip = Hex(0xC4523A),
            Pouch = Hex(0xEFAA35),
            Legs = Hex(0xE58A5E),
        },
    };
}
