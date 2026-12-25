using System.Numerics;

namespace Birds3D.TimeOfDay;

/// <summary>Where something stands in the sky, as a sailor would write it down.</summary>
/// <param name="Height">Degrees above the horizon; below zero it has set.</param>
/// <param name="Compass">Degrees from north over east: 90 is east, 180 south.</param>
public readonly record struct SkyPlace(double Height, double Compass)
{
    /// <summary>
    /// The same as a direction in a scene, of length 1. A scene has no north of its own: +X is right and -Z is away
    /// from the viewer. So somebody has to say which way the viewer looks.
    /// </summary>
    /// <param name="facing">The compass direction in which the camera looks, in degrees.</param>
    public Vector3 AsSeenFacing(float facing)
    {
        var (up, level) = Math.SinCos(double.DegreesToRadians(Height));
        var (right, ahead) = Math.SinCos(double.DegreesToRadians(Compass - facing));
        return new Vector3((float)(right * level), (float)up, (float)(-ahead * level));
    }
}
