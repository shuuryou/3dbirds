using System.Numerics;

namespace Birds3D.Flocking;

/// <summary>A place to sit. Outward points away from whatever it is attached to.</summary>
/// <param name="Facing">
/// The way a bird has to face here, for a ledge or a branch where a long tail needs room. Without it, a bird faces
/// whichever way it likes.
/// </param>
public readonly record struct Perch(Vector3 Position, Vector3 Outward, Vector3? Facing = null)
{
    /// <summary>The branch or rail that this place is on, if birds can shuffle along it.</summary>
    public PerchRow? Row { get; init; }

    /// <summary>
    /// True among blossom or loose snow: something comes down when a bird leaves. See <see cref="Engine.LooseLeaves"/>.
    /// </summary>
    public bool Sheds { get; init; }

    /// <summary>
    /// A place on the water, for birds that swim. Its height is that of the water. See <see cref="Swimming"/>.
    /// </summary>
    public bool IsAfloat { get; init; }

    /// <summary>The best seat in the house, such as the top of a mooring pole. See <see cref="SeatThieves"/>.</summary>
    public bool IsPrized { get; init; }
}
