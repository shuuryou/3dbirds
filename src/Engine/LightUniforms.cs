using System.Numerics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Engine;

/// <summary>Hands the <see cref="Look"/> and the lamps of a scene to the shaders.</summary>
static class LightUniforms
{
    // The elements of an array in a shader each have a name of their own.
    static readonly string[] LampPlaces = [.. Enumerable.Range(0, Lamp.Most).Select(i => $"uLampPlace[{i}]")];
    static readonly string[] LampColors = [.. Enumerable.Range(0, Lamp.Most).Select(i => $"uLampColor[{i}]")];

    /// <summary>
    /// Both shaders know the sky, because the world fades into it: fog has the color of the sky behind.
    /// </summary>
    public static void SetSky(ShaderProgram shader, Look look, Vector3 sunDirection, float time)
    {
        shader.Set("uSunDirection", sunDirection);
        shader.Set("uGlowDirection", look.GlowDirection ?? sunDirection);
        shader.Set("uSunColor", ToLinear(look.SunColor) * look.SunPower);
        shader.Set("uZenith", ToLinear(look.Zenith));
        shader.Set("uHorizon", ToLinear(look.Horizon));
        shader.Set("uMiddle", look.Middle is { } middle
            ? new Vector4(ToLinear(middle), look.MiddleHeight)
            : Vector4.Zero);
        shader.Set("uGlow", ToLinear(look.Glow) * look.GlowPower);
        shader.Set("uExposure", look.Exposure);
        shader.Set("uTime", time);
        shader.Set("uRainbow", look.Rainbow);
        SetDisc(shader, look);
        SetMoon(shader, look.Moon);

        var aurora = look.Aurora;
        shader.Set("uAurora", aurora?.Brightness ?? 0);         // at 0 the shader skips all of it
        if (aurora == null) return;
        shader.Set("uAuroraLow", ToLinear(aurora.Low));
        shader.Set("uAuroraHigh", ToLinear(aurora.High));
        shader.Set("uAuroraFlare", new Vector3(aurora.FlareFrom, aurora.FlareTo, aurora.Flare));
    }

    /// <summary>
    /// The shader compares directions by their dot product, which is the cosine of the angle between them. So the edge
    /// of the disc is a pair of cosines: where it begins, and where it is at full strength.
    /// </summary>
    static void SetDisc(ShaderProgram shader, Look look)
    {
        if (look.Disc is not { } disc)
        {
            shader.Set("uDiscEdge", new Vector2(0.99955f, 0.9998f));
            shader.Set("uDiscColor", ToLinear(look.SunColor) * look.SunPower * 6);
            shader.Set("uDiscRadius", 0f);
            shader.Set("uDiscSeas", 0f);
            return;
        }
        const float softEdge = 0.965f;
        float radius = disc.Radius * MathF.PI / 180;
        shader.Set("uDiscEdge", new Vector2(MathF.Cos(radius), MathF.Cos(radius * softEdge)));
        shader.Set("uDiscColor", ToLinear(disc.Color) * disc.Power);
        shader.Set("uDiscRadius", radius);
        shader.Set("uDiscSeas", disc.Seas);
    }

    static void SetMoon(ShaderProgram shader, MoonInSky? moon)
    {
        shader.Set("uMoon", moon == null ? Vector4.Zero : new Vector4(moon.Direction, moon.Radius * MathF.PI / 180));
        if (moon == null) return;           // with a radius of 0 the shader never asks for the rest
        shader.Set("uMoonLitFrom", moon.LitFrom);
        shader.Set("uMoonColor", ToLinear(moon.Color) * moon.Power);
    }

    public static void SetAir(ShaderProgram shader, Look look, IReadOnlyList<Lamp> lamps, Vector3 eye,
        float time)
    {
        shader.Set("uEye", eye);
        shader.Set("uAmbientSky", ToLinear(look.AmbientSky) * look.AmbientPower + AuroraOnTheLand(look.Aurora));
        shader.Set("uAmbientGround", ToLinear(look.AmbientGround) * look.AmbientPower);
        shader.Set("uBrightSide", ToLinear(look.BrightSide) * look.BrightSidePower);
        shader.Set("uFog", look.Fog);
        shader.Set("uMist", look.Mist);
        shader.Set("uMistFall", 1 / look.MistHeight);
        shader.Set("uWetness", look.Wetness);
        shader.Set("uGlassShine", look.GlassShine);
        shader.Set("uNightVision", look.NightVision);
        shader.Set("uRimLight", look.RimLight);
        shader.Set("uCloudShadows", look.CloudShadows);
        shader.Set("uShade", look.Daybreak is { } dawn
            ? new Vector2(dawn.Height - dawn.Sinks * time, dawn.Softness)
            : Vector2.Zero);
        shader.Set("uShadeHouses", look.Daybreak?.HouseWidth ?? 0);

        // Every lamp costs a little for every pixel in its reach. One that is out does not have to.
        int lit = 0;
        for (int i = 0; i < Math.Min(lamps.Count, Lamp.Most); i++)
        {
            float power = lamps[i].PowerAt(time);
            if (power <= 0) continue;
            shader.Set(LampPlaces[lit], new Vector4(lamps[i].Position, lamps[i].Reach));
            shader.Set(LampColors[lit], ToLinear(lamps[i].Color) * power);
            lit++;
        }
        shader.Set("uLampCount", lit);
    }

    /// <summary>
    /// The light of the aurora comes from all over the sky, so it falls on everything that faces up and has no
    /// shadows. That is exactly what ambient light is, and a little green in it is all we need.
    /// </summary>
    static Vector3 AuroraOnTheLand(Aurora? aurora) => aurora == null
        ? Vector3.Zero
        : ToLinear(aurora.Low) * (0.08f * aurora.Brightness + 0.035f * aurora.Flare);
}
