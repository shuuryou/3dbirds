using System.Numerics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Species.Families;

/// <summary>Blackbirds and their relatives: good legs, a good voice, mostly seen on the lawn.</summary>
public static class Thrushes
{
    public static readonly BirdSpecies Blackbird = new()
    {
        Name = "Blackbird",
        Latin = "Turdus merula",
        Scale = 0.62f,
        RealLength = 0.25f,
        Shape = new()
        {
            HalfWidth = 0.215f,
            HalfHeight = 0.23f,
            Pitch = 30,
            HeadRadius = 0.165f,
            HeadFlying = new(0.12f, 0.47f),
            BillLength = 0.18f,
            BillRadius = 0.038f,
            TailLength = 0.84f,
            TailHalfWidth = 0.17f,
            TailLift = 17,
            LegLength = 0.48f,
            WingLength = 1.0f,
        },
        Flight = new()
        {
            Speed = 7f,
            WingbeatsPerSecond = 5.5f,
            FlapAngle = 0.95f,
            Bounding = 0.25f,
            Spacing = 1.9f,
            Restlessness = 0.9f,
        },
        Plumage = new()
        {
            Body = (_, up) => up > 0 ? Hex(0x1F1E22) : Hex(0x242328),
            Head = _ => Hex(0x1E1D21),
            Wing = (_, chord) => chord > 0.5f ? Hex(0x302D2F) : Hex(0x1F1E22),
            Tail = (_, _) => Hex(0x1C1B1F),
            Bill = Hex(0xF0921C),
            Legs = Hex(0x3B2A20),
            EyeRing = Hex(0xF0A52E),
        },
    };

    public static readonly BirdSpecies BlackbirdHen = Blackbird with
    {
        Name = "Blackbird (female)",
        Plumage = Blackbird.Plumage with
        {
            Body = (along, up) =>
                up > 0.1f ? Hex(0x54432F)
                : along < 0.40f ? Hex(0x80634A)
                : Hex(0x695342),
            Head = direction => direction.Y < -0.35f && direction.Z > 0 ? Hex(0x9A8264) : Hex(0x584631),
            Wing = (_, chord) => chord > 0.5f ? Hex(0x4C3B2B) : Hex(0x5A4733),
            Tail = (_, _) => Hex(0x453523),
            Bill = Hex(0x9A7336),
            EyeRing = Hex(0x8C7248),
        },
    };

    static readonly Vector3 RobinRed = Hex(0xDD6B2B);

    public static readonly BirdSpecies Robin = new()
    {
        Name = "Robin",
        Latin = "Erithacus rubecula",
        Scale = 0.46f,
        RealLength = 0.14f,
        Shape = Tits.TitShape with
        {
            HalfWidth = 0.28f,
            HalfHeight = 0.29f,
            Pitch = 42,
            HeadRadius = 0.225f,
            HeadFlying = new(0.13f, 0.41f),
            EyeSize = 0.19f,
            BillLength = 0.13f,
            BillRadius = 0.034f,
            TailLength = 0.60f,
            TailLift = 20,
            LegLength = 0.54f,
            LegRadius = 0.013f,
        },
        Flight = Tits.TitFlight with
        {
            Speed = 6.3f,
            WingbeatsPerSecond = 7.5f,
            Bounding = 0.5f,
            Spacing = 1.8f,
            Restlessness = 1.2f,
        },
        Plumage = new()
        {
            Body = (along, up) =>
                up > 0.40f ? Hex(0x7C6A4C)
                : along < 0.40f && up < 0.10f ? RobinRed                        // the red breast
                : along < 0.40f ? Hex(0x98A2A6)                                 // with a gray edge
                : up > -0.45f ? Hex(0xC3B191)
                : Hex(0xEDE8DB),
            Head = direction =>
            {
                bool isFace = direction.Z > 0.05f && direction.Y < 0.42f;
                bool isThroat = direction.Y < -0.30f;
                if (isFace || isThroat) return RobinRed;
                bool isGrayEdge = direction.Z > -0.35f && direction.Y < 0.52f;
                return isGrayEdge ? Hex(0x98A2A6) : Hex(0x7C6A4C);
            },
            Wing = (_, chord) => chord > 0.5f ? Hex(0x66563D) : Hex(0x7A6745),
            Underwing = (_, chord) => chord < 0.45f ? Hex(0xD9C39A) : Hex(0x9A8E78),
            Tail = (_, _) => Hex(0x6B5638),
            Legs = Hex(0x5A3F30),
        },
    };
}
