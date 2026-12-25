using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// The moon where it really stands, in its real phase, for a scene that follows the clock. Nobody has to work out that
/// phase. The moon is a ball that the sun shines on, and we know where both of them are; the shader lights it like any
/// other ball, and what comes out is a crescent, a half or a full moon, leaning over the right way.
/// <para>
/// It only hangs in the sky. A scene that is lit by the moon uses a <see cref="SunDisc"/> with seas.
/// </para>
/// </summary>
/// <param name="Direction">From here to the moon, of length 1.</param>
/// <param name="LitFrom">Toward the sun, also when that is below the horizon.</param>
/// <param name="Radius">In degrees. The real one is 0.26, just like the sun.</param>
/// <param name="Power">Brightness, as with a lamp.</param>
public sealed record MoonInSky(Vector3 Direction, Vector3 LitFrom, float Radius, Vector3 Color, float Power);
