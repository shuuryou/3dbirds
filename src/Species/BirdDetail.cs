namespace Birds3D.Species;

/// <summary>
/// Tessellation settings for close views and the coarser meshes used at a distance and in the shadow pass.
/// </summary>
public sealed record BirdDetail
{
    /// <summary>Corners around the body and head.</summary>
    public required int SkinSides { get; init; }

    /// <summary>Rings per station of <see cref="BirdSkin"/>. The head has more, for finer plumage borders.</summary>
    public required float BodyRings { get; init; }
    public required float HeadRings { get; init; }

    public required int WingFeathers { get; init; }
    public required int TailFeathers { get; init; }

    /// <summary>Where the cells of a feather end, from 0 at the root to 1 at the tip.</summary>
    public required float[] FeatherRows { get; init; }

    /// <summary>Corners around small round things: legs, toes, bill.</summary>
    public required int RodSides { get; init; }

    public static readonly BirdDetail Fine = new()
    {
        SkinSides = 28,
        BodyRings = 2,
        HeadRings = 4,
        WingFeathers = 15,
        TailFeathers = 8,
        FeatherRows = [0, 0.30f, 0.60f, 0.86f, 1],
        RodSides = 6,
    };

    public static readonly BirdDetail Coarse = new()
    {
        SkinSides = 14,
        BodyRings = 1,
        HeadRings = 2,
        WingFeathers = 9,
        TailFeathers = 6,
        FeatherRows = [0, 0.50f, 0.86f, 1],
        RodSides = 3,
    };
}
