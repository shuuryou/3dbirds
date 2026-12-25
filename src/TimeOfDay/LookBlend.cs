using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.TimeOfDay;

/// <summary>
/// Everything between two <see cref="Look"/>s. Two lights are blended as amounts of light, not as the numbers of the
/// screen: halfway between orange and blue on the screen lies mud, and halfway between orange light and blue light lies
/// the soft rose of a real evening.
/// </summary>
static class LookBlend
{
    /// <param name="amount">0 is the first, 1 the second. At either end the result is exactly that one.</param>
    public static Look Mix(Look a, Look b, float amount)
    {
        if (amount <= 0 || ReferenceEquals(a, b)) return a;
        if (amount >= 1) return b;
        float Between(float from, float to) => from + (to - from) * amount;
        Vector3 Blend(Vector3 from, Vector3 to) =>
            FromLinear(Vector3.Lerp(ToLinear(from), ToLinear(to), amount));

        // A strong light and a weak one: the strong one also has more to say about the color.
        (Vector3 Color, float Power) BlendLight(Vector3 from, float fromPower, Vector3 to, float toPower)
        {
            float power = Between(fromPower, toPower);
            if (power <= 0) return (from, 0);
            var light = Vector3.Lerp(ToLinear(from) * fromPower, ToLinear(to) * toPower, amount);
            return (FromLinear(light / power), power);
        }

        var sun = BlendLight(a.SunColor, a.SunPower, b.SunColor, b.SunPower);
        var glow = BlendLight(a.Glow, a.GlowPower, b.Glow, b.GlowPower);
        var fromSky = BlendLight(a.AmbientSky, a.AmbientPower, b.AmbientSky, b.AmbientPower);
        var fromGround = BlendLight(a.AmbientGround, a.AmbientPower, b.AmbientGround, b.AmbientPower);
        var brightSide = BlendLight(a.BrightSide, a.BrightSidePower, b.BrightSide, b.BrightSidePower);
        return a with
        {
            SunColor = sun.Color,
            SunPower = sun.Power,
            Glow = glow.Color,
            GlowPower = glow.Power,
            AmbientSky = fromSky.Color,
            AmbientGround = fromGround.Color,
            AmbientPower = fromSky.Power,
            BrightSide = brightSide.Color,
            BrightSidePower = brightSide.Power,
            Zenith = Blend(a.Zenith, b.Zenith),
            Horizon = Blend(a.Horizon, b.Horizon),
            // A sky without a third color is one in which that color lies on the horizon, and looks like it.
            Middle = a.Middle == null && b.Middle == null ? null : Blend(a.Middle ?? a.Horizon, b.Middle ?? b.Horizon),
            MiddleHeight = Between(a.Middle == null ? 0 : a.MiddleHeight, b.Middle == null ? 0 : b.MiddleHeight),
            Fog = Between(a.Fog, b.Fog),
            Mist = Between(a.Mist, b.Mist),
            MistHeight = Between(a.MistHeight, b.MistHeight),
            Clouds = Between(a.Clouds, b.Clouds),
            CloudShadows = Between(a.CloudShadows, b.CloudShadows),
            Stars = Between(a.Stars, b.Stars),
            Wetness = Between(a.Wetness, b.Wetness),
            GlassShine = Between(a.GlassShine, b.GlassShine),
            NightVision = Between(a.NightVision, b.NightVision),
            RimLight = Between(a.RimLight, b.RimLight),
            Exposure = Between(a.Exposure, b.Exposure),
        };
    }
}
