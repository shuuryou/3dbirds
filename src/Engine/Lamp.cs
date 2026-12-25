using System.Numerics;
using Birds3D.TimeOfDay;

namespace Birds3D.Engine;

/// <summary>
/// A light that hangs somewhere, for scenes after dark. The sun is so far away that it only has a direction; a lamp
/// has a position, and what it lights gets darker with distance. Lamps cast no shadows: each would need shadow maps of
/// its own. The shader looks at every lamp for every pixel, so there can only be a few (<see cref="Most"/>).
/// </summary>
/// <param name="Power">Brightness; 20 suits a street lamp four meters up.</param>
/// <param name="Reach">Meters. Beyond this it lights nothing at all.</param>
/// <param name="Halo">Radius in meters of the soft glow in the air around it, 0 for none.</param>
/// <param name="Flicker">0 is steady, 0.3 a fire: the share of its power that comes and goes.</param>
/// <param name="Dimmer">
/// For a light that somebody else switches, such as a neon tube with a bad contact: the share of its power, 0..1, at a
/// time in seconds.
/// </param>
/// <param name="Switch">For a scene that follows the clock: whoever turns it on and off. Its halo goes with it.</param>
public sealed record Lamp(Vector3 Position, Vector3 Color, float Power, float Reach = 14, float Halo = 0,
    float Flicker = 0, Func<float, float>? Dimmer = null, LightSwitch? Switch = null)
{
    /// <summary>The same number is at the top of world.frag.</summary>
    public const int Most = 8;

    /// <summary>
    /// A flame is never twice the same, yet not random either. Waves whose lengths do not fit into each other look
    /// like that: together they never repeat. The place shifts them, so two fires do not flicker in step.
    /// </summary>
    public float PowerAt(float time) => Switch == null ? PowerWhenOn(time) : PowerWhenOn(time) * Switch.Level;

    float PowerWhenOn(float time)
    {
        if (Dimmer != null) return Power * Dimmer(time);
        if (Flicker <= 0) return Power;
        float phase = time + Position.X * 3.7f;
        float waves = MathF.Sin(phase * 3.1f) + 0.6f * MathF.Sin(phase * 7.7f) + 0.4f * MathF.Sin(phase * 13.3f);
        return Power * (1 + Flicker * waves / 2);
    }
}
