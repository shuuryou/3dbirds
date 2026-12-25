using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// Somebody who disturbs the water. There is no mesh for the waves: the shader works out for every pixel of the lake
/// how much each of these tilts the surface there, and as water is a mirror, a tilted surface shows another piece of
/// the world. See wakeSlope in world.frag. Whoever swims adds one to <see cref="Stage.Wakes"/>, every frame.
/// </summary>
/// <param name="Place">Where the water is disturbed; the height does not matter.</param>
/// <param name="Velocity">
/// Meters per second. Without any there are only rings around it. With more than a meter and a half the water tears,
/// and is white.
/// </param>
public readonly record struct Wake(Vector3 Place, Vector3 Velocity)
{
    /// <summary>As many as the shader knows; the rest swims without. MOST_WAKES in world.frag.</summary>
    public const int Most = 48;
}
