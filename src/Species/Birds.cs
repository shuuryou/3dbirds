using Birds3D.Species.Families;

namespace Birds3D.Species;

/// <summary>
/// Species registry for model checks and portraits. Declare base species before variants in each family. Partial
/// classes have undefined field order across files. Keep cross-family dependencies acyclic.
/// </summary>
public static class Birds
{
    /// <summary>All variants included in --check and --portraits.</summary>
    public static readonly BirdSpecies[] All =
    [
        Tits.ShimaEnaga,
        Tits.LongTailedTit,
        Tits.BlueTit,
        Tits.GreatTit,
        Thrushes.Blackbird,
        Thrushes.BlackbirdHen,
        Thrushes.Robin,
        Starlings.Starling,
        Sparrows.HouseSparrow,
        Sparrows.HouseSparrowHen,
        Swallows.BarnSwallow,
        Pigeons.FeralPigeon,
        Pigeons.CheckeredPigeon,
        Pigeons.DarkPigeon,
        Pigeons.RustyPigeon,
        Pigeons.WhitePigeon,
        Crows.SiberianJay,
        Crows.CarrionCrow,
        Crows.HoodedCrow,
        Crows.Jackdaw,
        Owls.BarnOwl,
        Pelicans.Pelican,
        Cranes.RedCrownedCrane,
        Flamingos.LesserFlamingo,
        Parrots.ScarletMacaw,
        Parrots.BlueAndYellowMacaw,
        Parrots.RingNeckedParakeet,
        Parrots.RingNeckedParakeetHen,
        Auks.Puffin,
        Auks.PuffinWithFish,
        WhiteEyes.JapaneseWhiteEye,
        Gulls.YellowLeggedGull,
        Gulls.BlackHeadedGull,
        Icterids.YellowHeadedBlackbird,
        Icterids.YellowHeadedBlackbirdHen,
        Icterids.RedWingedBlackbird,
        Quails.GambelsQuail,
        Quails.GambelsQuailChick,
        Petrels.SnowPetrel,
        Petrels.CapePetrel,
        Geese.CanadaGoose,
        Loons.CommonLoon,
        Waxwings.BohemianWaxwing,
    ];
}
