using System.Numerics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>What one <see cref="Palazzo"/> looks like. Lengths in meters.</summary>
public sealed record PalazzoStyle
{
    public float Width { get; init; } = 7;
    public float Depth { get; init; } = 8;

    /// <summary>How many floors there are above the ground floor.</summary>
    public int Floors { get; init; } = 2;
    public Vector3 Plaster { get; init; } = Hex(0xD08A4A);
    public Vector3 Shutters { get; init; } = Hex(0x2F6B4F);

    /// <summary>
    /// Three or more tall windows side by side on the first floor, with a balcony. 0 for a house without such airs.
    /// </summary>
    public int GrandWindows { get; init; }

    /// <summary>A striped awning over the ground floor, for a cafe.</summary>
    public Vector3? Awning { get; init; }

    /// <summary>
    /// A wooden terrace on the roof, where the ladies of Venice used to bleach their hair in the sun.
    /// </summary>
    public bool HasRoofTerrace { get; init; }

    /// <summary>False in the distance, where nobody can count the slats of a shutter.</summary>
    public bool IsDetailed { get; init; } = true;
}
