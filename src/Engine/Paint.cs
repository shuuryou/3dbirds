using System.Numerics;

namespace Birds3D.Engine;

/// <summary>Colors are plain sRGB vectors in 0..1; this keeps mixing and jittering trivial.</summary>
public static class Paint
{
    /// <summary>A color written the way web pages do: 0xRRGGBB.</summary>
    public static Vector3 Hex(uint rgb)
    {
        uint red = (rgb >> 16) & 255;
        uint green = (rgb >> 8) & 255;
        uint blue = rgb & 255;
        return new Vector3(red / 255f, green / 255f, blue / 255f);
    }

    /// <summary>Blends from <paramref name="a"/> (amount 0) to <paramref name="b"/> (amount 1).</summary>
    public static Vector3 Mix(Vector3 a, Vector3 b, float amount) => Vector3.Lerp(a, b, Math.Clamp(amount, 0f, 1f));

    /// <summary>Makes a color randomly lighter or darker, by at most <paramref name="amount"/> (0.1 = 10%).</summary>
    public static Vector3 Jitter(this Vector3 color, Random rng, float amount)
    {
        float brightness = 1f + (rng.NextSingle() * 2f - 1f) * amount;
        return Vector3.Clamp(color * brightness, Vector3.Zero, Vector3.One);
    }

    /// <summary>
    /// Colors on a screen (sRGB) are not proportional to light: 0.5 looks half as bright, but is only a fifth of the
    /// light. Adding lights together is only right in real, "linear" amounts. The shader converts back at the end.
    /// </summary>
    public static Vector3 ToLinear(Vector3 color) =>
        new(MathF.Pow(color.X, 2.2f), MathF.Pow(color.Y, 2.2f), MathF.Pow(color.Z, 2.2f));

    /// <summary>The way back, from an amount of light to a color.</summary>
    public static Vector3 FromLinear(Vector3 light) =>
        new(MathF.Pow(light.X, 1 / 2.2f), MathF.Pow(light.Y, 1 / 2.2f), MathF.Pow(light.Z, 1 / 2.2f));
}
