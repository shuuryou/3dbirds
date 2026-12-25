using System.Numerics;
using Birds3D.Engine;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Hokkaido;

/// <summary>
/// The farm in the snow at every hour. We look west. In the morning the sun stands behind our left shoulder, and before
/// it reaches us it has already found the volcano: for a few minutes that is the only thing in the world with a color.
/// In the afternoon it goes down behind the farmhouse, and the snow turns blue.
/// </summary>
static class HokkaidoHours
{
    /// <summary>This one was there first: a winter morning, with a pale sun.</summary>
    static readonly Look WinterDay = new()
    {
        SunColor = Hex(0xFFE2BF),
        SunPower = 2.5f,
        Zenith = Hex(0x4F86CC),
        Horizon = Hex(0xDCE4F0),
        Glow = Hex(0xFFD0A0),
        GlowPower = 0.3f,
        AmbientSky = Hex(0x9DB9E3),
        AmbientGround = Hex(0xB4C0D6),
        AmbientPower = 0.72f,
        Fog = 0.0026f,
        Clouds = 0.35f,
        GlassShine = 0.45f,
    };

    static readonly Look HighSun = WinterDay with { SunColor = Hex(0xFFF2E0), GlowPower = 0.2f, Exposure = 0.60f };

    /// <summary>Snow throws every bit of light back, so a night with snow is never dark.</summary>
    static readonly Look Night = new()
    {
        SunColor = Hex(0xB8CCFF),
        SunPower = 0.95f,
        Zenith = Hex(0x0C1A48),
        Horizon = Hex(0x3E5C9A),
        GlowPower = 0,
        AmbientSky = Hex(0x6C8CDC),
        AmbientGround = Hex(0x7088C4),
        AmbientPower = 0.30f,
        Fog = 0.0026f,
        Clouds = 0.14f,
        Stars = 1.3f,
        NightVision = 0.35f,
        RimLight = 0.4f,
        Exposure = 0.85f,
    };

    // ---- Morning: cold and clear --------------------------------------------------------------------------

    static readonly KeyMoment[] Morning =
    [
        new(-12, Night),
        new(-7, Night with
        {
            SunPower = 0.42f,
            Zenith = Hex(0x1A3A8C),
            Middle = Hex(0x6A80C4),
            MiddleHeight = 0.24f,
            Horizon = Hex(0x6484C0),
            AmbientPower = 0.38f,
            BrightSide = Hex(0xE0B8D8),
            BrightSidePower = 0.05f,
            Stars = 0.4f,
            NightVision = 0.15f,
            GlassShine = 0.15f,
        }),
        new(-3, WinterDay with
        {
            SunPower = 0.08f,
            Zenith = Hex(0x3468B8),
            Middle = Hex(0xD0A4C8),
            MiddleHeight = 0.34f,
            Horizon = Hex(0x7C9CD0),
            GlowPower = 0,
            AmbientSky = Hex(0x90AEEC),
            AmbientGround = Hex(0x9CB0DC),
            AmbientPower = 0.50f,
            BrightSide = Hex(0xFFC0CC),
            BrightSidePower = 0.18f,
            Fog = 0.0018f,
            Clouds = 0.22f,
            Exposure = 0.86f,
            GlassShine = 0.35f,
        }),
        new(DayCycle.Sunset, WinterDay with
        {
            SunColor = Hex(0xFF7860),
            SunPower = 0,
            Zenith = Hex(0x4680C8),
            Middle = Hex(0xE4B0CC),
            MiddleHeight = 0.38f,
            Horizon = Hex(0x7098D4),
            GlowPower = 0,
            AmbientSky = Hex(0x9AB6EC),
            AmbientPower = 0.60f,
            BrightSide = Hex(0xFFBCB0),
            BrightSidePower = 0.30f,
            Fog = 0.0014f,
            Clouds = 0.20f,
            Exposure = 0.84f,
        }),
        new(3, WinterDay with
        {
            SunColor = Hex(0xFF8C66),
            SunPower = 3.4f,
            Zenith = Hex(0x3C7CCC),
            Middle = Hex(0xD8C4DC),
            MiddleHeight = 0.26f,
            Horizon = Hex(0x94B4E0),
            GlowPower = 0,
            AmbientPower = 0.64f,
            BrightSide = Hex(0xFFC8B0),
            BrightSidePower = 0.20f,
            Fog = 0.0016f,
            Clouds = 0.26f,
            Exposure = 0.75f,
        }),
        new(11, WinterDay),
        new(28, WinterDay),
        new(55, HighSun),
    ];

    // ---- Evening: gold behind the house, and then blue ----------------------------------------------------

    static readonly KeyMoment[] Evening =
    [
        new(-12, Night),
        new(-7, Night with
        {
            SunPower = 0.36f,
            Zenith = Hex(0x182E80),
            Middle = Hex(0x5C74BC),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xB48CB0),
            Glow = Hex(0xFF8458),
            GlowPower = 0.35f,
            AmbientSky = Hex(0x7490E8),
            AmbientGround = Hex(0x7C90D0),
            AmbientPower = 0.38f,
            Stars = 0.35f,
            NightVision = 0.12f,
            GlassShine = 0.12f,
        }),
        new(-3, WinterDay with
        {
            SunPower = 0.08f,
            Zenith = Hex(0x2C50A8),
            Middle = Hex(0xA890C4),
            MiddleHeight = 0.24f,
            Horizon = Hex(0xF4A48C),
            Glow = Hex(0xFF7848),
            GlowPower = 0.70f,
            AmbientSky = Hex(0x8CA4F0),
            AmbientGround = Hex(0x94A4DC),
            AmbientPower = 0.48f,
            BrightSide = Hex(0xFF9C90),
            BrightSidePower = 0.18f,
            Clouds = 0.30f,
            Exposure = 0.86f,
            GlassShine = 0.3f,
        }),
        new(DayCycle.Sunset, WinterDay with
        {
            SunColor = Hex(0xFF5830),
            SunPower = 0,
            Zenith = Hex(0x406CB8),
            Middle = Hex(0xE8B0A8),
            MiddleHeight = 0.22f,
            Horizon = Hex(0xFFB478),
            Glow = Hex(0xFF8848),
            GlowPower = 0.80f,
            AmbientSky = Hex(0x9CB0EE),
            AmbientGround = Hex(0xA0ACDC),
            AmbientPower = 0.58f,
            BrightSide = Hex(0xFFA880),
            BrightSidePower = 0.34f,
            Exposure = 0.80f,
        }),
        new(3, WinterDay with
        {
            SunColor = Hex(0xFF8848),
            SunPower = 3.8f,
            Zenith = Hex(0x4478C4),
            Middle = Hex(0xF0CCB4),
            MiddleHeight = 0.20f,
            Horizon = Hex(0xFFD09C),
            Glow = Hex(0xFFA058),
            GlowPower = 0.70f,
            AmbientSky = Hex(0x98B4F0),
            AmbientPower = 0.62f,
            BrightSide = Hex(0xFFBC88),
            BrightSidePower = 0.26f,
            Exposure = 0.74f,
        }),
        new(9, WinterDay with
        {
            SunColor = Hex(0xFFC080),
            SunPower = 3.0f,
            Zenith = Hex(0x4880CA),
            Horizon = Hex(0xF2E4D4),
            Glow = Hex(0xFFC488),
            GlowPower = 0.48f,
            Exposure = 0.70f,
        }),
        new(17, WinterDay),
        new(28, WinterDay),
        new(55, HighSun),
    ];

    const float Facing = 278;

    /// <summary>Woods and low hills all around, and in the picture a little more of both.</summary>
    /// <param name="compass">Degrees from north over east.</param>
    static float HeightOfWoods(float compass)
    {
        float fromMiddle = MathF.Abs(MathF.IEEERemainder(compass - Facing, 360));
        return 2 + 1.5f * SmoothStep(60, 35, fromMiddle);
    }

    public static DayCycle Create() => new()
    {
        Facing = Facing,
        NightLight = new(-0.55f, 0.56f, 0.60f),
        Morning = Morning,
        Evening = Evening,
        Surroundings = new Surroundings(HeightOfWoods, Distance: 62, HouseWidth: 0),
    };
}
