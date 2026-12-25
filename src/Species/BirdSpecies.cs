namespace Birds3D.Species;

/// <summary>
/// One kind of bird. All lengths are in body lengths (the body itself is 1 long, facing +Z), then multiplied by
/// <see cref="Scale"/>. To add a bird, copy a relative in the folder Families and change the numbers.
/// </summary>
public sealed record BirdSpecies
{
    public required string Name { get; init; }
    public required string Latin { get; init; }

    /// <summary>
    /// Body length on screen in meters. Small birds are exaggerated so they stay visible, unless the user asks for real
    /// sizes, see <see cref="RealLength"/>.
    /// </summary>
    public required float Scale { get; init; }

    /// <summary>
    /// How long the real bird is, in meters: from the tip of the bill to the tip of the tail, as in every field guide.
    /// </summary>
    public required float RealLength { get; init; }

    public Shape Shape { get; init; } = new();
    public required Plumage Plumage { get; init; }
    public FlightStyle Flight { get; init; } = new();
}
