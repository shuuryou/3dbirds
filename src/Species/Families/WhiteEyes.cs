using System.Numerics;
using static Birds3D.Engine.Paint;
using static Birds3D.Species.Plumage;

namespace Birds3D.Species.Families;

/// <summary>
/// White-eyes, a hundred kinds of small green birds between Africa and Japan, all in the same spectacles.
/// </summary>
public static class WhiteEyes
{
    static readonly Vector3 Olive = Hex(0x73742F);
    static readonly Vector3 DarkOlive = Hex(0x5C632C);
    static readonly Vector3 Lemon = Hex(0xD0B23A);
    static readonly Vector3 Flank = Hex(0xC4B9AC);

    /// <summary>
    /// The mejiro, which simply means white eye. It comes to the cherry trees for the nectar, and it cannot sit next to
    /// another one without leaning against it.
    /// </summary>
    public static readonly BirdSpecies JapaneseWhiteEye = new()
    {
        Name = "Japanese white-eye (mejiro)",
        Latin = "Zosterops japonicus",
        Scale = 0.42f,
        RealLength = 0.115f,
        Shape = Tits.TitShape with
        {
            HalfWidth = 0.27f,
            HalfHeight = 0.28f,
            Pitch = 40,
            HeadRadius = 0.225f,
            HeadFlying = new(0.12f, 0.42f),
            EyeSize = 0.20f,
            EyeRingSize = 1.60f,
            EyeForward = 0.58f,
            BillLength = 0.15f,             // fine and slightly bent, to reach the bottom of a flower
            BillRadius = 0.032f,
            BillHook = 0.16f,
            TailLength = 0.44f,
            TailHalfWidth = 0.11f,
            TailLift = 14,
        },
        Flight = Tits.TitFlight with { Huddles = true },
        Plumage = new()
        {
            Body = (along, up) =>
                up > 0.25f ? Mix(Olive, DarkOlive, along)
                : along < 0.04f ? Lemon                                 // the bib
                : along > 0.84f ? Lemon                                 // and the same yellow under the tail
                : up < -0.75f ? Hex(0xEDE8DE)
                : Flank,
            Head = direction =>
                direction.Y < -0.12f && direction.Z > -0.35f ? Lemon
                : direction.Z > 0.72f && direction.Y < 0.22f ? Hex(0x55542A)        // a dark line to the bill
                : Olive,
            Wing = (_, chord) => chord < 0.5f ? Hex(0x6A7030) : Hex(0x4E5530),
            Underwing = (_, chord) => chord < 0.4f ? Hex(0xE6E0B8) : Hex(0x9A9A84),
            Tail = (_, _) => Hex(0x525A2E),
            Bill = Hex(0x33343A),
            Legs = Hex(0x5B6168),
            EyeRing = White,
        },
    };
}
