using System.Numerics;
using Birds3D.Engine;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Market;

/// <summary>
/// Lighting by solar elevation in degrees. The camera faces north-northwest. Winter sunsets cast shadows across
/// the square, while the summer sun sets behind the houses.
/// </summary>
static class MarketHours
{
    /// <summary>
    /// The last light comes from everywhere and nowhere. A weak blue sun gives things a side.
    /// </summary>
    static readonly Look Night = new()
    {
        SunColor = Hex(0xA9B8FF),
        SunPower = 0.52f,
        Zenith = Hex(0x141C4C),
        Horizon = Hex(0x5A5C96),
        GlowPower = 0,
        AmbientSky = Hex(0x7A8CD8),
        AmbientGround = Hex(0x8C8CC8),
        AmbientPower = 0.24f,
        Fog = 0.0040f,
        Clouds = 0.35f,
        Stars = 0.4f,                       // between the snow clouds; and where there are stars, one may fall
        Exposure = 0.95f,
        RimLight = 0.6f,
    };

    /// <summary>In the small hours it clears up. That is when it gets really cold.</summary>
    static readonly Look BeforeDawn = Night with
    {
        Zenith = Hex(0x0E1746),
        Horizon = Hex(0x4C5A98),
        Clouds = 0.16f,
        Stars = 0.9f,
    };

    /// <summary>A clear day in winter: a low sun with a little gold in it, and shadows as blue as the sky.</summary>
    static readonly Look WinterNoon = new()
    {
        SunColor = Hex(0xFFE2BC),
        SunPower = 3.0f,
        Zenith = Hex(0x2064C6),
        Horizon = Hex(0xC6DCF3),
        Glow = Hex(0xFFE0B0),
        GlowPower = 0.25f,
        AmbientSky = Hex(0x9DBEF2),
        AmbientGround = Hex(0xA8B6D8),
        AmbientPower = 0.62f,
        BrightSide = Hex(0xE8EEFF),
        BrightSidePower = 0.16f,
        Fog = 0.0030f,
        Clouds = 0.40f,
        Exposure = 0.71f,
        GlassShine = 0.50f,
    };

    static readonly Look SummerNoon = WinterNoon with
    {
        SunColor = Hex(0xFFF4E2),
        SunPower = 2.6f,
        Zenith = Hex(0x2E6FC6),
        AmbientPower = 0.70f,
        Exposure = 0.56f,
    };

    // ---- Morning: cool and clear --------------------------------------------------------------------------

    /// <summary>
    /// The sun rises behind us, so what we see opposite is the shadow of the earth itself: a blue-gray band on the
    /// horizon, with a rosy one on top of it where the first light already hits the air. It sinks as the sun rises.
    /// </summary>
    static readonly KeyMoment[] Morning =
    [
        new(-12, BeforeDawn),
        new(-8, BeforeDawn with
        {
            Zenith = Hex(0x14307E),
            Middle = Hex(0x5A6EB4),
            MiddleHeight = 0.26f,
            Horizon = Hex(0x5274B4),
            AmbientPower = 0.30f,
            SunPower = 0.30f,
            Stars = 0.45f,
            GlassShine = 0.15f,
        }),
        new(-4, BeforeDawn with
        {
            Zenith = Hex(0x2A5CB0),
            Middle = Hex(0xC79CC8),
            MiddleHeight = 0.23f,
            Horizon = Hex(0x6E90CC),
            BrightSide = Hex(0xFFC8D0),
            BrightSidePower = 0.14f,
            AmbientSky = Hex(0x8FB0EE),
            AmbientGround = Hex(0x98A8D0),
            AmbientPower = 0.44f,
            SunPower = 0.10f,
            Stars = 0,
            Exposure = 0.92f,
            RimLight = 0.3f,
            GlassShine = 0.35f,
        }),
        new(DayCycle.Sunset, WinterNoon with
        {
            SunColor = Hex(0xFF7A5A),
            SunPower = 0,
            Zenith = Hex(0x4482C8),
            Middle = Hex(0xF2B4C0),
            MiddleHeight = 0.18f,
            Horizon = Hex(0x92AEDC),
            BrightSide = Hex(0xFFC0A8),
            BrightSidePower = 0.34f,
            GlowPower = 0,
            AmbientSky = Hex(0x9CB9EE),
            AmbientPower = 0.58f,
            Exposure = 0.84f,
            Clouds = 0.25f,
        }),
        new(2.5f, WinterNoon with
        {
            SunColor = Hex(0xFF8E68),
            SunPower = 2.0f,
            Zenith = Hex(0x4484CC),
            Middle = Hex(0xEEC6CC),
            MiddleHeight = 0.13f,
            Horizon = Hex(0xB2C6E4),
            BrightSide = Hex(0xFFC8A8),
            BrightSidePower = 0.30f,
            GlowPower = 0,
            AmbientPower = 0.62f,
            Exposure = 0.77f,
            Clouds = 0.28f,
        }),
        new(7, WinterNoon with
        {
            SunColor = Hex(0xFFC592),
            SunPower = 2.5f,
            Zenith = Hex(0x3E7ECC),
            Horizon = Hex(0xD6E0EE),
            GlowPower = 0.1f,
            Exposure = 0.71f,
            Clouds = 0.32f,
        }),
        new(14, WinterNoon),
        new(45, SummerNoon),
    ];

    // ---- Evening: gold, red, and then the blue hour -------------------------------------------------------

    static readonly KeyMoment[] Evening =
    [
        new(-12, Night),
        new(-8, Night with
        {
            SunPower = 0.34f,
            Zenith = Hex(0x182A74),
            Middle = Hex(0x5560AA),
            MiddleHeight = 0.26f,
            Horizon = Hex(0x9A70A0),
            Glow = Hex(0xFF7A50),
            GlowPower = 0.30f,
            AmbientSky = Hex(0x7E94E6),
            AmbientPower = 0.29f,
            BrightSide = Hex(0xD0A0C0),
            BrightSidePower = 0.05f,
            GlassShine = 0.12f,
        }),
        new(-4, Night with
        {
            SunPower = 0.10f,
            Stars = 0,
            Zenith = Hex(0x24429E),
            Middle = Hex(0xA87EB6),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xE68C80),
            Glow = Hex(0xFF6E40),
            GlowPower = 0.65f,
            AmbientSky = Hex(0x8CACEC),
            AmbientGround = Hex(0x9498D8),
            AmbientPower = 0.40f,
            BrightSide = Hex(0xE8A8A0),
            BrightSidePower = 0.20f,
            Fog = 0.0036f,
            Exposure = 0.90f,
            RimLight = 0.3f,
            GlassShine = 0.35f,
        }),
        new(DayCycle.Sunset, WinterNoon with
        {
            SunColor = Hex(0xFF4A22),
            SunPower = 0,
            Zenith = Hex(0x3A5EB2),
            Middle = Hex(0xEE9C92),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xFFA05C),
            Glow = Hex(0xFF7038),
            GlowPower = 0.85f,
            AmbientSky = Hex(0x9CB6EE),
            AmbientGround = Hex(0x9CA6E0),
            AmbientPower = 0.50f,
            BrightSide = Hex(0xFFAE7C),
            BrightSidePower = 0.42f,
            Exposure = 0.84f,
        }),
        new(2.5f, WinterNoon with
        {
            SunColor = Hex(0xFF6630),
            SunPower = 4.4f,
            Zenith = Hex(0x4270C0),
            Middle = Hex(0xF2B49C),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xFFBC74),
            Glow = Hex(0xFF8A48),
            GlowPower = 0.75f,
            AmbientSky = Hex(0x9CB2F4),
            AmbientGround = Hex(0x9CACE0),
            AmbientPower = 0.55f,
            BrightSide = Hex(0xFFB07C),
            BrightSidePower = 0.44f,
            Exposure = 0.79f,
        }),
        new(7, WinterNoon with
        {
            SunColor = Hex(0xFFA75E),
            SunPower = 3.4f,
            Zenith = Hex(0x3672C6),
            Middle = Hex(0xDCD8DC),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xF6DCB8),
            Glow = Hex(0xFFB878),
            GlowPower = 0.50f,
            AmbientSky = Hex(0x9EB9F2),
            AmbientPower = 0.60f,
            BrightSide = Hex(0xFFC898),
            BrightSidePower = 0.30f,
            Exposure = 0.73f,
        }),
        new(14, WinterNoon),
        new(45, SummerNoon),
    ];

    /// <summary>
    /// Behind us stand houses as tall as those in the picture. But in the west the road goes down to the river, and
    /// that is where the last light comes from in winter.
    /// </summary>
    /// <param name="compass">Degrees from north over east.</param>
    static float HeightOfTown(float compass) =>
        6.5f - 8.5f * SmoothStep(196, 214, compass) * SmoothStep(300, 270, compass);

    public static DayCycle Create() => new()
    {
        Facing = 338,
        NightLight = new(-0.50f, 0.66f, 0.56f),
        Morning = Morning,
        Evening = Evening,
        Surroundings = new Surroundings(HeightOfTown, Distance: 62, HouseWidth: 7.5f),
    };
}
