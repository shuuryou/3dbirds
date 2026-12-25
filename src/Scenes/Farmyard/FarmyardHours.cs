using System.Numerics;
using Birds3D.Engine;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Farmyard;

/// <summary>
/// The farm at every hour of a summer that never ends. We look north-west. So the sun rises on our right and rakes over
/// the wheat, and on an evening in June it goes down in the picture, behind the hills on the left. At noon it stands
/// behind us.
/// <para>
/// The morning at 25 degrees was there first: that is eight o'clock in July.
/// </para>
/// </summary>
static class FarmyardHours
{
    static readonly Look Morning25 = new()
    {
        SunColor = Hex(0xFFE3B4),
        SunPower = 2.9f,
        Zenith = Hex(0x2C7AD2),
        Horizon = Hex(0xE6EEEA),
        Glow = Hex(0xFFE0A8),
        GlowPower = 0.35f,
        AmbientSky = Hex(0x9CC0E8),
        AmbientGround = Hex(0x8A8A66),
        AmbientPower = 0.70f,
        Fog = 0.0030f,
        Mist = 0.28f,                       // the night's dew, lifting off the fields
        Clouds = 0.34f,
    };

    static readonly Look Noon = Morning25 with
    {
        SunColor = Hex(0xFFF6E4),
        Zenith = Hex(0x2A74D0),
        Horizon = Hex(0xDCEAF2),
        GlowPower = 0.2f,
        Mist = 0.05f,
        Clouds = 0.42f,
        Exposure = 0.66f,
    };

    /// <summary>Moonlight, which is blue only because our eyes say so. Nothing here is quite dark.</summary>
    static readonly Look Night = new()
    {
        SunColor = Hex(0xB4C8FF),
        SunPower = 1.05f,
        Zenith = Hex(0x0C1844),
        Horizon = Hex(0x38528A),
        GlowPower = 0,
        AmbientSky = Hex(0x7090D8),
        AmbientGround = Hex(0x5C7490),
        AmbientPower = 0.34f,
        Fog = 0.0030f,
        Mist = 0.34f,
        Clouds = 0.12f,
        Stars = 1.5f,
        NightVision = 0.45f,
        RimLight = 0.3f,
        Exposure = 0.95f,
    };

    // ---- Morning: dew and thin mist -----------------------------------------------------------------------

    static readonly KeyMoment[] Morning =
    [
        new(-12, Night),
        new(-7, Night with
        {
            SunPower = 0.55f,
            Zenith = Hex(0x1C4496),
            Middle = Hex(0x7E9CD0),
            MiddleHeight = 0.20f,
            Horizon = Hex(0xE498A8),
            Glow = Hex(0xFFB08C),
            GlowPower = 0.40f,
            AmbientSky = Hex(0x86A4E8),
            AmbientPower = 0.46f,
            Mist = 0.40f,
            Stars = 0.5f,
            NightVision = 0.18f,
        }),
        new(DayCycle.Sunset, Morning25 with
        {
            SunColor = Hex(0xFF8A5C),
            SunPower = 0,
            Zenith = Hex(0x3C80D4),
            Middle = Hex(0xEEAEC0),
            MiddleHeight = 0.20f,
            Horizon = Hex(0xFFB484),
            Glow = Hex(0xFFA060),
            GlowPower = 0.75f,
            AmbientSky = Hex(0xA8C0F2),
            AmbientGround = Hex(0x92968C),
            AmbientPower = 0.74f,
            BrightSide = Hex(0xFFB89C),
            BrightSidePower = 0.26f,
            Mist = 0.44f,
            Clouds = 0.28f,
            RimLight = 0.3f,
            Exposure = 0.88f,
        }),
        new(4, Morning25 with
        {
            SunColor = Hex(0xFFA45C),
            SunPower = 3.9f,
            Zenith = Hex(0x347ED6),
            Middle = Hex(0xEEDCDC),
            MiddleHeight = 0.18f,
            Horizon = Hex(0xFFD8A4),
            Glow = Hex(0xFFBC70),
            GlowPower = 0.65f,
            AmbientPower = 0.68f,
            BrightSide = Hex(0xFFD0A8),
            BrightSidePower = 0.18f,
            Mist = 0.40f,
            RimLight = 0.3f,
            Exposure = 0.78f,
        }),
        new(12, Morning25 with
        {
            SunColor = Hex(0xFFD092),
            SunPower = 3.0f,
            Mist = 0.34f,
        }),
        new(24, Morning25),
        new(50, Noon),
    ];

    // ---- Evening: a long one ------------------------------------------------------------------------------

    static readonly KeyMoment[] Evening =
    [
        new(-12, Night),
        new(-7, Night with
        {
            SunPower = 0.55f,
            Zenith = Hex(0x1A3888),
            Middle = Hex(0x6C80C4),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xE88060),
            Glow = Hex(0xFF7C44),
            GlowPower = 0.50f,
            AmbientSky = Hex(0x849CE8),
            AmbientGround = Hex(0x6C7C98),
            AmbientPower = 0.46f,
            Mist = 0.24f,
            Stars = 0.45f,
            NightVision = 0.18f,
        }),
        new(-3.5f, Morning25 with
        {
            SunPower = 0.12f,
            Zenith = Hex(0x2448A4),
            Middle = Hex(0xB87CA8),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xFA7C44),
            Glow = Hex(0xFF6C30),
            GlowPower = 0.85f,
            AmbientSky = Hex(0x9CB0F0),
            AmbientGround = Hex(0x808C94),
            AmbientPower = 0.62f,
            BrightSide = Hex(0xFF9C80),
            BrightSidePower = 0.16f,
            Fog = 0.0024f,
            Mist = 0.14f,
            RimLight = 0.4f,
            Exposure = 0.90f,
        }),
        new(DayCycle.Sunset, Morning25 with
        {
            SunColor = Hex(0xFF5C28),
            SunPower = 0,
            Zenith = Hex(0x2A56B4),
            Middle = Hex(0xE08C80),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xFF8A38),
            Glow = Hex(0xFF7C30),
            GlowPower = 0.80f,
            AmbientSky = Hex(0xA8BCF0),
            AmbientGround = Hex(0x8C9080),
            AmbientPower = 0.72f,
            BrightSide = Hex(0xFFB080),
            BrightSidePower = 0.22f,
            Fog = 0.0024f,
            Mist = 0.12f,
            RimLight = 0.4f,
            Exposure = 0.78f,
        }),
        new(5, Morning25 with
        {
            SunColor = Hex(0xFF9040),
            SunPower = 4.8f,
            Zenith = Hex(0x2A62BC),
            Middle = Hex(0xE4B48C),
            MiddleHeight = 0.22f,
            Horizon = Hex(0xFFAC4C),
            Glow = Hex(0xFFA048),
            GlowPower = 0.75f,
            AmbientSky = Hex(0xA4C0EE),
            AmbientPower = 0.74f,
            BrightSide = Hex(0xFFC890),
            BrightSidePower = 0.22f,
            Fog = 0.0025f,
            Mist = 0.12f,
            RimLight = 0.3f,
            Exposure = 0.68f,
        }),
        new(14, Morning25 with
        {
            SunColor = Hex(0xFFBE70),
            SunPower = 4.0f,
            Zenith = Hex(0x2466C4),
            Middle = Hex(0xB4CCE0),
            MiddleHeight = 0.18f,
            Horizon = Hex(0xF4D8A8),
            Glow = Hex(0xFFC474),
            GlowPower = 0.60f,
            AmbientPower = 0.76f,
            Fog = 0.0027f,
            Mist = 0.10f,
            RimLight = 0.15f,
        }),
        new(50, Noon),
    ];

    /// <summary>Only the hills in the picture are high enough to take the sun away before it sets.</summary>
    /// <param name="compass">Degrees from north over east.</param>
    static float HeightOfHills(float compass)
    {
        float fromMiddle = MathF.Abs(MathF.IEEERemainder(compass - Facing, 360));
        return 1 + 3.6f * SmoothStep(60, 35, fromMiddle);
    }

    const float Facing = 324;

    public static DayCycle Create() => new()
    {
        Facing = Facing,
        NightLight = new(-0.52f, 0.60f, 0.60f),
        Morning = Morning,
        Evening = Evening,
        Surroundings = new Surroundings(HeightOfHills, Distance: 60, HouseWidth: 0),
    };
}
