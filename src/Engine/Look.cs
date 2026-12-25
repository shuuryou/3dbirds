using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// The light and air of a scene. Colors are sRGB; each "Power" multiplies the color before it, so light can be
/// brighter than white. The shaders bring the result back into what a screen can show.
/// </summary>
public sealed record Look
{
    /// <summary>Points from the scene toward the sun. Only the direction counts, not the length.</summary>
    public Vector3 SunDirection { get; init; } = new(-0.5f, 0.5f, 0.6f);
    public Vector3 SunColor { get; init; } = Paint.Hex(0xFFF1DC);
    public float SunPower { get; init; } = 2.6f;

    /// <summary>The sky straight up.</summary>
    public Vector3 Zenith { get; init; } = Paint.Hex(0x5E93CF);

    /// <summary>The sky at eye level. It is also the color of the fog, so far things melt into the sky.</summary>
    public Vector3 Horizon { get; init; } = Paint.Hex(0xDCE8F2);

    /// <summary>
    /// A third color between the horizon and the zenith, for the hour after sunset. The sky then runs from orange to
    /// blue, and those two do not mix well: halfway lies gray. The real sky takes a way around it, through a pale
    /// green.
    /// </summary>
    public Vector3? Middle { get; init; }

    /// <summary>How high that color lies: 0 is the horizon, 1 straight up. 0.15 is a hand's breadth.</summary>
    public float MiddleHeight { get; init; } = 0.15f;

    /// <summary>
    /// Where the sky is brightest, if that is not where the light comes from: after sunset the glow of the sun is still
    /// there, while the shadows already belong to the moon. Null means the sun, as usual.
    /// </summary>
    public Vector3? GlowDirection { get; init; }

    /// <summary>The moon in the sky of a scene that follows the clock.</summary>
    public MoonInSky? Moon { get; init; }

    /// <summary>The haze around the sun.</summary>
    public Vector3 Glow { get; init; } = Paint.Hex(0xFFD9A8);
    public float GlowPower { get; init; } = 0.35f;

    /// <summary>
    /// Light that reaches the shadows: from the sky onto surfaces that face up, and bounced off the ground onto
    /// surfaces that face down. Without it every shadow would be black.
    /// </summary>
    public Vector3 AmbientSky { get; init; } = Paint.Hex(0xA9C4E6);
    public Vector3 AmbientGround { get; init; } = Paint.Hex(0x8C8C8C);
    public float AmbientPower { get; init; } = 0.9f;

    /// <summary>
    /// The half of the sky where the sun stands, or has just gone down, is far brighter than the other half. This light
    /// comes from there: so wide that it throws no shadows, yet it gives round things a bright and a dark side when the
    /// sun itself does not reach them. Without it, a snowball in the shade is a white spot on white.
    /// </summary>
    public Vector3 BrightSide { get; init; } = Paint.Hex(0xFFFFFF);
    public float BrightSidePower { get; init; }

    /// <summary>A sun that one can look at, see <see cref="SunDisc"/>. Without it, it is a small dazzling
    /// spot.</summary>
    public SunDisc? Disc { get; init; }

    /// <summary>Haze with distance: 0.002 is a clear day, 0.006 is thick.</summary>
    public float Fog { get; init; } = 0.0045f;

    /// <summary>Extra fog hugging the ground, 0..1.</summary>
    public float Mist { get; init; }

    /// <summary>
    /// The height in meters at which only a third of that mist is left. A few meters is dew on a meadow. With 15 it is
    /// the haze over a hot plain: the foot of a far mountain drowns in it, and the summit seems to float.
    /// </summary>
    public float MistHeight { get; init; } = 1 / 0.45f;

    /// <summary>Cloud cover, 0..1.</summary>
    public float Clouds { get; init; } = 0.5f;

    /// <summary>
    /// For the minutes after sunrise, when the sun has only reached the treetops. Without it the whole scene is lit.
    /// </summary>
    public Daybreak? Daybreak { get; init; }

    /// <summary>
    /// How dark the shadows are that the clouds drag over land and sea on a windy day; 0 for none, 1 for black.
    /// </summary>
    public float CloudShadows { get; init; }

    /// <summary>Brightness of the stars, 0 for none. Above 1 a multitude of faint ones joins in.</summary>
    public float Stars { get; init; }

    /// <summary>Northern lights, if there are any tonight.</summary>
    public Aurora? Aurora { get; init; }

    /// <summary>
    /// A rainbow, 0 for none and 1 for a bright one. It always stands exactly opposite the sun, so it is only in view
    /// if the sun is behind the camera, and low: the higher the sun, the deeper the bow sinks below the horizon.
    /// </summary>
    public float Rainbow { get; init; }

    /// <summary>
    /// How wet everything is, 0..1. Wet leaves and stones are little mirrors: they flash where they catch the sun.
    /// </summary>
    public float Wetness { get; init; }

    /// <summary>
    /// How strongly dark window panes mirror the sky, 0..1. Only for windows on a <see cref="TimeOfDay.LightSwitch"/>.
    /// </summary>
    public float GlassShine { get; init; }

    /// <summary>
    /// How much of the color of things is lost in the dark, 0..1. The part of our eye that sees colors needs more
    /// light than the moon can give; the other part, which takes over at night, only knows bright and dark. What a
    /// lamp shines on keeps its color, and that is why a single candle looks so warm.
    /// </summary>
    public float NightVision { get; init; }

    /// <summary>
    /// A bright edge around birds that have the light behind them, 0 for none. Fluffy feathers at the edge catch the
    /// light and send it on to us, so a dark bird stands out from a dark wall. Photographers call it rim light.
    /// </summary>
    public float RimLight { get; init; }

    /// <summary>Overall brightness, like the exposure of a photograph.</summary>
    public float Exposure { get; init; } = 0.70f;
}
